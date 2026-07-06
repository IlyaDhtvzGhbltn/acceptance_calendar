using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.IO.Compression;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Update;

public sealed class UpdateAttachmentCommandHandler
    : IRequestHandler<UpdateAttachmentCommand, Result<AttachmentDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IFileStorage _fileStorage;
    private readonly ILogger<UpdateAttachmentCommandHandler> _logger;

    public UpdateAttachmentCommandHandler(
        IApplicationDbContext context,
        IFileStorage fileStorage,
        ILogger<UpdateAttachmentCommandHandler> logger)
    {
        _context = context;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task<Result<AttachmentDto>> Handle(
        UpdateAttachmentCommand request, CancellationToken ct)
    {
        var attachment = await _context.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct);

        if (attachment is null)
            return Result.Failure<AttachmentDto>(Error.FileNotFound);

        try
        {
            // Check if this is a ZIP file from ONLYOFFICE (changes.zip)
            var fileStream = request.FileStream;
            
            // Try to detect ZIP format by magic bytes
            byte[] buffer = new byte[4];
            var bytesRead = await fileStream.ReadAsync(buffer, 0, 4, ct);
            
            bool isZip = bytesRead >= 4 && buffer[0] == 0x50 && buffer[1] == 0x4B && 
                        buffer[2] == 0x03 && buffer[3] == 0x04; // ZIP magic bytes: "PK\x03\x04"
            
            _logger.LogInformation("[ONLYOFFICE] File is ZIP: {IsZip}", isZip);

            Stream fileToSave = fileStream;
            long fileSizeToSave = request.FileSize;

            if (isZip)
            {
                // Reset stream position to beginning
                fileStream.Seek(0, SeekOrigin.Begin);
                
                try
                {
                    // Extract the document from ZIP
                    using (var zipArchive = new ZipArchive(fileStream, ZipArchiveMode.Read, leaveOpen: false))
                    {
                        _logger.LogInformation("[ONLYOFFICE] ZIP entries count: {Count}", zipArchive.Entries.Count);
                        
                        // Log all entries
                        foreach (var entry in zipArchive.Entries)
                        {
                            _logger.LogInformation("[ONLYOFFICE] ZIP entry: {Name} ({Size} bytes)", 
                                entry.Name, entry.Length);
                        }

                        // Look for the document file (could be in subdirectories)
                        var documentEntry = zipArchive.Entries.FirstOrDefault(e => 
                            (e.Name.EndsWith(".docx") || e.Name.EndsWith(".xlsx") || 
                             e.Name.EndsWith(".pptx") || e.Name.EndsWith(".doc") ||
                             e.Name.EndsWith(".xls") || e.Name.EndsWith(".ppt")) && 
                            !e.Name.EndsWith("/"));

                        if (documentEntry != null)
                        {
                            _logger.LogInformation("[ONLYOFFICE] Found document in ZIP: {Name}", documentEntry.Name);
                            
                            // Extract to memory stream
                            using (var entryStream = documentEntry.Open())
                            {
                                var memoryStream = new MemoryStream();
                                await entryStream.CopyToAsync(memoryStream, ct);
                                memoryStream.Seek(0, SeekOrigin.Begin);
                                
                                fileToSave = memoryStream;
                                fileSizeToSave = memoryStream.Length;
                                
                                _logger.LogInformation("[ONLYOFFICE] Extracted document size: {Size}", fileSizeToSave);
                            }
                        }
                        else
                        {
                            _logger.LogWarning("[ONLYOFFICE] No document found in ZIP, using first entry");
                            if (zipArchive.Entries.Count > 0)
                            {
                                var firstEntry = zipArchive.Entries[0];
                                using (var entryStream = firstEntry.Open())
                                {
                                    var memoryStream = new MemoryStream();
                                    await entryStream.CopyToAsync(memoryStream, ct);
                                    memoryStream.Seek(0, SeekOrigin.Begin);
                                    fileToSave = memoryStream;
                                    fileSizeToSave = memoryStream.Length;
                                }
                            }
                        }
                    }
                }
                catch (Exception zipEx)
                {
                    _logger.LogError(zipEx, "[ONLYOFFICE] Failed to extract ZIP, will save as-is");
                    fileStream.Seek(0, SeekOrigin.Begin);
                    fileToSave = fileStream;
                    fileSizeToSave = request.FileSize;
                }
            }
            else
            {
                // Not a ZIP, reset and save as-is
                fileStream.Seek(0, SeekOrigin.Begin);
                fileToSave = fileStream;
                fileSizeToSave = request.FileSize;
            }

            // Save the file content to storage
            await _fileStorage.SaveAsync(attachment.StoragePath, fileToSave, ct);

            // Update attachment metadata
            attachment.UpdateFileSize(fileSizeToSave);

            _context.Attachments.Update(attachment);
            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("[ONLYOFFICE] File updated successfully: {AttachmentId}, size={Size}", 
                request.AttachmentId, fileSizeToSave);

            // Get updated DTO
            var dto = await _context.ProjectAttachmentDtoAsync(attachment.Id, ct);
            return Result.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ONLYOFFICE] Failed to update file: {AttachmentId}", request.AttachmentId);
            return Result.Failure<AttachmentDto>(Error.FileStorageError);
        }
    }
}

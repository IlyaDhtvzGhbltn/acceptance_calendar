using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Contracts.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Contracts.Queries.GetContractFiles;

// Дерево всех файлов ГК (этапы → цепочки доработок → задачи/подзадачи) для вкладки «Файлы».
public sealed record GetContractFilesQuery(Guid ContractId)
    : IRequest<Result<ContractFilesTreeDto>>;

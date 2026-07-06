import { Modal, Button, Spin, App, Alert } from 'antd';
import { DownloadOutlined, SaveOutlined } from '@ant-design/icons';
import { useState, useEffect, useRef } from 'react';
import type { AttachmentDto } from '../../api/types';
import { downloadFile } from '../../utils/downloadFile';
import { downloadAttachment, waitForAttachmentSave } from '../../api/attachments';
import { useUpdateAttachment } from '../../hooks/useAttachments';

// Add CSS for fullscreen modal
const modalStyles = `
  .file-viewer-modal .ant-modal {
    width: 98vw !important;
    height: 98vh !important;
    max-width: 98vw !important;
    top: 1vh !important;
    left: 1vw !important;
    right: 1vw !important;
    margin: 0 !important;
  }
  .ant-modal-container {
      height: 550px !important;
  }
  .file-viewer-modal .ant-modal-content {
    display: flex !important;
    flex-direction: column !important;
  }
  .file-viewer-modal .ant-modal-body {
    flex: 1 !important;
    overflow: hidden !important;
    padding: 0 !important;
    display: flex !important;
    flex-direction: column !important;
  }
  .ant-modal-body {
    height: 85% !important;
  }
  .file-viewer-modal #editor {
    height: 100% !important;
    flex: 1 !important;
  }
  .ant-spin-container{
    height: 100% !important;
  }
`;

// Inject styles
if (typeof document !== 'undefined' && !document.getElementById('file-viewer-modal-styles')) {
  const styleEl = document.createElement('style');
  styleEl.id = 'file-viewer-modal-styles';
  styleEl.innerHTML = modalStyles;
  document.head.appendChild(styleEl);
}

declare global {
  interface Window {
    DocsAPI?: any;
  }
}

interface FileViewerModalProps {
  attachment: AttachmentDto | null;
  open: boolean;
  onClose: () => void;
  canEdit?: boolean;
  documentServerUrl?: string; // URL ONLYOFFICE Document Server
}

// Editable formats: Word, Excel
const EDITABLE_FORMATS = ['docx', 'doc', 'xlsx', 'xls'];

function getFileExtension(filename: string): string {
  const parts = filename.split('.');
  return parts.length > 1 ? parts[parts.length - 1].toLowerCase() : '';
}

function isEditableFormat(filename: string): boolean {
  const ext = getFileExtension(filename);
  return EDITABLE_FORMATS.includes(ext);
}

function isImageFormat(filename: string): boolean {
  const ext = getFileExtension(filename);
  return ['png', 'jpg', 'jpeg', 'gif', 'webp'].includes(ext);
}

export default function FileViewerModal({
  attachment,
  open,
  onClose,
  canEdit = false,
  documentServerUrl = 'http://localhost:8080', // Default ONLYOFFICE Document Server URL
}: FileViewerModalProps) {
  const { message: antdMessage } = App.useApp();
  const [loading, setLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [imageUrl, setImageUrl] = useState<string>('');
  const [showImagePreview, setShowImagePreview] = useState(false);
  const editorRef = useRef<HTMLDivElement>(null);
  const [showEditor, setShowEditor] = useState(false);
  const editorInstanceRef = useRef<any>(null);
  const updateAttachment = useUpdateAttachment();

  // DEBUG: Log component state
  useEffect(() => {
    console.log('[FileViewerModal] *** COMPONENT STATE ***', {
      attachment: attachment?.id,
      open,
      canEdit,
      showEditor,
      isSaving,
    });
  }, [attachment?.id, open, canEdit, showEditor, isSaving]);

  useEffect(() => {
    // Load ONLYOFFICE API script when component mounts
    const scriptId = 'onlyoffice-script';
    
    if (!document.getElementById(scriptId)) {
      console.log('[FileViewerModal] Loading ONLYOFFICE API from:', `${documentServerUrl}/web-apps/apps/api/documents/api.js`);
      
      const script = document.createElement('script');
      script.id = scriptId;
      script.src = `${documentServerUrl}/web-apps/apps/api/documents/api.js`;
      script.async = true;
      
      script.onload = () => {
        console.log('[FileViewerModal] ✓ ONLYOFFICE API script loaded');
        
        // Wait for DocsAPI to be available
        let attempts = 0;
        const checkDocsAPI = setInterval(() => {
          if (window.DocsAPI) {
            console.log('[FileViewerModal] ✓ DocsAPI is available');
            clearInterval(checkDocsAPI);
          } else {
            attempts++;
            if (attempts > 50) {
              console.warn('[FileViewerModal] ⚠ DocsAPI not available after 50 attempts');
              clearInterval(checkDocsAPI);
            }
          }
        }, 100);
      };
      
      script.onerror = () => {
        console.error('[FileViewerModal] ✗ Failed to load ONLYOFFICE API from:', script.src);
        antdMessage.error(`Не удалось загрузить ONLYOFFICE из ${documentServerUrl}`);
      };
      
      document.head.appendChild(script);
    } else {
      console.log('[FileViewerModal] ONLYOFFICE API script already loaded');
    }
  }, [documentServerUrl, antdMessage]);

  useEffect(() => {
    if (!open) {
      console.log('[FileViewerModal] Modal closed');
      return;
    }

    if (!attachment) {
      console.log('[FileViewerModal] No attachment');
      return;
    }

    console.log('[FileViewerModal] Modal opened:', {
      attachment: attachment.originalName,
      canEdit: canEdit,
      ownerId: attachment.ownerId,
      isEditableFormat: isEditableFormat(attachment.originalName),
    });

    // Small delay to ensure DOM is ready
    const timer = setTimeout(() => {
      loadDocumentInEditor();
    }, 100);

    return () => clearTimeout(timer);
  }, [open, attachment?.id]);

  const loadDocumentInEditor = async () => {
    if (!attachment) {
      console.warn('[FileViewerModal] No attachment provided');
      return;
    }

    console.log('[FileViewerModal] Starting document load for:', attachment.originalName);

    try {
      setLoading(true);

      const ext = getFileExtension(attachment.originalName);
      const canEditFile = canEdit && isEditableFormat(attachment.originalName);

      console.log('[FileViewerModal] File ext:', ext, 'canEdit:', canEditFile);

      // For images, show preview
      if (isImageFormat(attachment.originalName)) {
        console.log('[FileViewerModal] Loading as image');
        const blob = await downloadAttachment(attachment.id);
        const fileUrl = URL.createObjectURL(blob);
        setImageUrl(fileUrl);
        setShowImagePreview(true);
        setLoading(false);
        return;
      }

      // For Office documents, use ONLYOFFICE
      if (!isEditableFormat(attachment.originalName)) {
        console.warn('[FileViewerModal] File format not supported for editing');
        setLoading(false);
        return;
      }

      console.log('[FileViewerModal] Loading as Office document');

      // Wait for DocsAPI to be available with timeout
      const waitForDocsAPI = async (timeoutMs = 5000): Promise<any> => {
        const startTime = Date.now();
        
        return new Promise((resolve, reject) => {
          const checkDocsAPI = () => {
            console.log('[FileViewerModal] Checking for DocsAPI...');
            
            if (window.DocsAPI) {
              console.log('[FileViewerModal] ✓ DocsAPI found!');
              resolve(window.DocsAPI);
              return;
            }

            const elapsedTime = Date.now() - startTime;
            if (elapsedTime > timeoutMs) {
              console.error('[FileViewerModal] ✗ Timeout waiting for DocsAPI');
              reject(new Error(`ONLYOFFICE API not available after ${timeoutMs}ms`));
              return;
            }

            setTimeout(checkDocsAPI, 100);
          };

          checkDocsAPI();
        });
      };

      let DocsAPI;
      try {
        DocsAPI = await waitForDocsAPI(10000);
      } catch (error) {
        console.error('[FileViewerModal] Failed to get DocsAPI:', error);
        throw new Error('ONLYOFFICE Document Server не готов. Проверьте подключение.');
      }

      // Ensure editor ref exists
      if (!editorRef.current) {
        console.error('[FileViewerModal] Editor ref not found');
        throw new Error('Editor container not ready');
      }

      console.log('[FileViewerModal] Editor ref exists, element:', editorRef.current);

      // Construct full URL for ONLYOFFICE (which runs in Docker container)
      // Use host.docker.internal for Docker Desktop to access backend on Windows host
      const onlyofficeBackendUrl = import.meta.env.VITE_ONLYOFFICE_BACKEND_URL || 'http://host.docker.internal:5273';
      const fileUrl = `${onlyofficeBackendUrl}/api/attachments/${attachment.id}/download`;
      console.log('[FileViewerModal] ONLYOFFICE will download from:', fileUrl);
      // ONLYOFFICE требует точные типы документов: word, cell, slide, pdf, diagram
      let docType = 'word';
      if (ext === 'xlsx' || ext === 'xls') {
        docType = 'cell'; // Excel файлы
      } else if (ext === 'pptx' || ext === 'ppt') {
        docType = 'slide'; // PowerPoint файлы
      }

      console.log('[FileViewerModal] Configuration:', {
        documentType: docType,
        fileType: ext,
        fileUrl,
        mode: canEditFile ? 'edit' : 'view',
      });

      const config = {
        type: 'desktop',
        document: {
          fileType: ext,
          key: `${attachment.id}-${Date.now()}`,
          title: attachment.originalName,
          url: fileUrl,
          permissions: {
            download: true,
            edit: canEditFile,
          },
        },
        documentType: docType,
        editorConfig: {
          mode: canEditFile ? 'edit' : 'view',
          user: {
            id: 'local-user',
            name: 'User',
          },
          customization: {
            autosave: false,
            comments: false,
            toolbar: true,
            hideRightMenu: false,
            hideNotes: true,
            chat: false,
          },
          callbackUrl: `${onlyofficeBackendUrl}/api/attachments/${attachment.id}/callback`,
        },
        events: {
          onDocumentReady: () => {
            console.log('[FileViewerModal] ✓✓✓ Document ready');
            console.log('[FileViewerModal] Available methods:', 
              Object.getOwnPropertyNames(Object.getPrototypeOf(editorInstanceRef.current || {}))
                .filter(m => !m.startsWith('_'))
                .slice(0, 20)
            );
            setLoading(false);
            setShowEditor(true);
          },
          onDocumentStateChange: (event: any) => {
            console.log('[FileViewerModal] Document state changed:', event);
          },
          onDownloadAs: (event: any) => {
            console.log('[FileViewerModal] onDownloadAs event:', event);
          },
          onRequestSaveAs: (event: any) => {
            console.log('[FileViewerModal] onRequestSaveAs event:', event);
          },
          onSave: (event: any) => {
            console.log('[FileViewerModal] onSave event:', event);
          },
          onError: (event: any) => {
            console.error('[FileViewerModal] ✗ ONLYOFFICE error event:', event);
            const errorData = event?.data;
            console.error('[FileViewerModal] Error data:', errorData);
            if (typeof errorData === 'object') {
              console.error('[FileViewerModal] Error details:', JSON.stringify(errorData, null, 2));
            }
            const errorMessage = errorData?.code ? `Error ${errorData.code}: ${errorData.message}` : String(errorData);
            antdMessage.error(`Ошибка редактора: ${errorMessage}`);
            setLoading(false);
          },
          onWarning: (event: any) => {
            console.warn('[FileViewerModal] ⚠ ONLYOFFICE warning:', event);
          },
          onRequestClose: () => {
            console.log('[FileViewerModal] Editor close requested, isSaving=', isSaving);
            // Don't close modal if save is in progress - handleSave will close after backend confirms
            if (!isSaving) {
              onClose();
            } else {
              console.log('[FileViewerModal] Save in progress, not closing modal');
            }
          },
        },
      };

      console.log('[FileViewerModal] Initializing editor with DocsAPI:', !!DocsAPI);
      console.log('[FileViewerModal] Full config:', JSON.stringify(config, null, 2));

      try {
        const docEditor = DocsAPI.DocEditor('editor', config);
        editorInstanceRef.current = docEditor;
        setShowEditor(true);
        console.log('[FileViewerModal] ✓ Editor initialized successfully');
      } catch (initError) {
        console.error('[FileViewerModal] ✗ DocEditor initialization failed:', initError);
        throw new Error(`Failed to initialize editor: ${initError instanceof Error ? initError.message : String(initError)}`);
      }
    } catch (error) {
      console.error('[FileViewerModal] Fatal error:', error);
      antdMessage.error(`Ошибка: ${error instanceof Error ? error.message : 'Unknown error'}`);
      setLoading(false);
    }
  };

  const handleDownload = async () => {
    if (!attachment) return;
    try {
      setLoading(true);
      await downloadFile(attachment.id, attachment.originalName);
    } catch {
      antdMessage.error('Ошибка скачивания файла');
    } finally {
      setLoading(false);
    }
  };

  const handleSave = async () => {
    console.log('[FileViewerModal] ⚡ SAVE BUTTON CLICKED!!!', {
      attachment: attachment?.id,
      canEdit,
      showEditor,
      isSaving,
      editorRef: !!editorRef.current,
      editorInstance: !!editorInstanceRef.current,
    });
    setIsSaving(true);

    if (!attachment) {
      console.warn('[FileViewerModal] No attachment!');
      setIsSaving(false);
      return;
    }

    if (editorInstanceRef.current && typeof editorInstanceRef.current.serviceCommand === 'function') {
      try {
        console.log('[FileViewerModal] Step 1: Sending /wait-for-save to backend...');
        // Отправляем /wait-for-save БЕЗ await
        const savePromise = waitForAttachmentSave(attachment.id);
        
        console.log('[FileViewerModal] Step 1b: Waiting 500ms for backend to create listener...');
        // CRITICAL: Ждем 500ms чтобы сервер успел создать TaskCompletionSource и слушать callback
        await new Promise(resolve => setTimeout(resolve, 500));
        
        console.log('[FileViewerModal] Step 2: Closing editor to finalize save');
        antdMessage.destroy();
        antdMessage.loading('Сохраняю документ...');
        
        // Close editor - OnlyOffice will send final callback with status=4 and the saved file
        console.log('[FileViewerModal] Destroying editor to trigger final save callback');
        try {
          editorInstanceRef.current.destroyEditor();
          console.log('[FileViewerModal] Editor destroyed, waiting for OnlyOffice callback...');
        } catch (err) {
          console.error('[FileViewerModal] destroyEditor error:', err);
          throw err;
        }
        
        console.log('[FileViewerModal] Step 3: Waiting for backend callback confirmation...');
        const result = await savePromise;
        
        antdMessage.destroy();
        
        if (result.saved) {
          console.log('[FileViewerModal] Step 4: ✓ Backend confirmed, closing');
          antdMessage.success('Файл успешно сохранен!');
          
          setTimeout(() => {
            setIsSaving(false);
            onClose();
          }, 500);
        } else {
          console.warn('[FileViewerModal] Backend save failed');
          antdMessage.error('Ошибка сохранения файла');
          setIsSaving(false);
        }
      } catch (error) {
        console.error('[FileViewerModal] Save error:', error);
        setIsSaving(false);
        antdMessage.destroy();
        antdMessage.error('Ошибка: ' + (error instanceof Error ? error.message : 'неизвестная ошибка'));
      }
    }
  };

  if (!attachment) return null;

  const canEditFile = canEdit && isEditableFormat(attachment.originalName);

  // DEBUG: Log footer rendering
  console.log('[FileViewerModal] RENDERING FOOTER', {
    showEditor,
    canEdit,
    canEditFile,
    footerButtons: showEditor ? (canEdit ? 'Close + Save' : 'Close only') : 'Close + Download',
  });

  return (
    <>
      <Modal
        title={`Просмотр файла: ${attachment.originalName}`}
        open={open}
        onCancel={onClose}
        wrapperClassName="file-viewer-modal"
        footer={showEditor ? [
          <Button key="close" onClick={onClose} disabled={isSaving}>
            Закрыть
          </Button>,
          ...(canEdit ? [
            <Button
              key="save"
              type="primary"
              icon={<SaveOutlined />}
              loading={isSaving}
              disabled={isSaving}
              onClick={() => {
                console.log('[FileViewerModal] Save button onClick fired');
                handleSave();
              }}
            >
              {isSaving ? 'Сохраняется...' : 'Сохранить'}
            </Button>,
          ] : []),
        ] : [
          <Button key="close" onClick={onClose}>
            Закрыть
          </Button>,
          <Button
            key="download"
            type="primary"
            icon={<DownloadOutlined />}
            loading={loading}
            onClick={handleDownload}
          >
            Скачать
          </Button>,
        ]}
        width="98vw"
        style={{ 
          padding: 0,
        }}
        bodyStyle={{ 
          padding: 0,
          margin: 0,
          height: '100%',
        }}
      >
        <Spin 
          spinning={loading} 
          tip={loading ? 'Загрузка редактора ONLYOFFICE...' : ''}
          size="large"
          style={{ 
            width: '100%', 
            height: '100%',
            display: 'flex', 
            flexDirection: 'column',
          }}
        >
          {/* File Info - always show */}
          <div style={{ marginBottom: 12, padding: '8px 0', display: showEditor ? 'none' : 'block', flexShrink: 0 }}>
            <p style={{ margin: '4px 0', fontSize: '14px' }}>
              <strong>Файл:</strong> {attachment.originalName}
            </p>
            <p style={{ margin: '4px 0', fontSize: '14px' }}>
              <strong>Тип:</strong> {attachment.documentTypeName || '—'}
            </p>
            <p style={{ margin: '4px 0', fontSize: '14px' }}>
              <strong>Загружен:</strong> {attachment.uploadedByName} ({new Date(attachment.uploadedAt).toLocaleDateString()})
            </p>
          </div>

          {/* Status Messages */}
          {isEditableFormat(attachment.originalName) && !showEditor && (
            <Alert
              message="Документ открывается в ONLYOFFICE"
              description={
                loading 
                  ? 'Пожалуйста, ожидайте загрузки редактора...' 
                  : canEditFile 
                    ? 'Вы можете редактировать документ. Используйте кнопку Сохранить в редакторе.' 
                    : 'Документ открывается в режиме просмотра'
              }
              type="info"
              style={{ marginBottom: 8, display: showEditor ? 'none' : 'block', flexShrink: 0 }}
            />
          )}

          {loading && !showEditor && (
            <div style={{ marginTop: 20, textAlign: 'center', color: '#666', flexShrink: 0 }}>
              <p style={{ margin: '8px 0' }}>Инициализация ONLYOFFICE Document Server...</p>
              <p style={{ fontSize: '12px', margin: '8px 0' }}>Документ должен открыться в течение нескольких секунд</p>
            </div>
          )}

          {/* ONLYOFFICE Editor Container - ALWAYS in DOM */}
          <div
            id="editor"
            ref={editorRef}
            style={{
              width: '100%',
              display: 'block',
              border: '1px solid #e8e8e8',
              overflow: 'hidden',
            }}
          />
        </Spin>
      </Modal>

      {/* Image Preview Modal */}
      <Modal
        title={`Предпросмотр: ${attachment.originalName}`}
        open={showImagePreview}
        onCancel={() => setShowImagePreview(false)}
        footer={[
          <Button key="close" onClick={() => setShowImagePreview(false)}>
            Закрыть
          </Button>,
        ]}
        width={800}
      >
        <div style={{ textAlign: 'center', maxHeight: '500px', overflow: 'auto' }}>
          {imageUrl && <img src={imageUrl} alt={attachment.originalName} style={{ maxWidth: '100%' }} />}
        </div>
      </Modal>
    </>
  );
}

import { useState, useEffect } from 'react';
import { Card, Space, Button, Alert } from 'antd';
import { CheckCircleOutlined, CloseCircleOutlined, LoadingOutlined } from '@ant-design/icons';

interface OnlyOfficeDiagnosticsProps {
  documentServerUrl?: string;
}

export default function OnlyOfficeDiagnostics({
  documentServerUrl = 'http://localhost:8080',
}: OnlyOfficeDiagnosticsProps) {
  const [status, setStatus] = useState<'checking' | 'success' | 'error'>('checking');
  const [message, setMessage] = useState('Проверка подключения...');
  const [details, setDetails] = useState<Record<string, any>>({});

  const runDiagnostics = async () => {
    setStatus('checking');
    setMessage('Проверка подключения...');
    setDetails({});

    try {
      // 1. Check if Document Server responds
      console.log(`[1/4] Checking Document Server at ${documentServerUrl}`);
      const healthResponse = await fetch(`${documentServerUrl}/healthcheck`, {
        method: 'GET',
        headers: { Accept: 'application/json' },
      }).catch((e) => {
        throw new Error(`Document Server не доступен: ${e.message}`);
      });

      if (!healthResponse.ok) {
        throw new Error(`Document Server вернул статус ${healthResponse.status}`);
      }

      const healthData = await healthResponse.json();
      setDetails((prev) => ({
        ...prev,
        documentServerHealth: 'OK',
        serverResponse: JSON.stringify(healthData),
      }));
      console.log('✓ Document Server health check passed');

      // 2. Check if API script is accessible
      console.log('[2/4] Checking API script accessibility');
      const scriptUrl = `${documentServerUrl}/web-apps/apps/api/documents/api.js`;
      const scriptResponse = await fetch(scriptUrl, { method: 'HEAD' }).catch((e) => {
        throw new Error(`Cannot access API script: ${e.message}`);
      });

      if (!scriptResponse.ok) {
        throw new Error(`API script returned status ${scriptResponse.status}`);
      }

      setDetails((prev) => ({
        ...prev,
        apiScriptAccessible: 'OK',
        apiScriptUrl: scriptUrl,
      }));
      console.log('✓ API script is accessible');

      // 3. Try to load ONLYOFFICE API
      console.log('[3/4] Loading ONLYOFFICE API');
      if (!document.getElementById('diagnostic-onlyoffice-script')) {
        const script = document.createElement('script');
        script.id = 'diagnostic-onlyoffice-script';
        script.src = scriptUrl;
        script.async = true;

        script.onload = () => {
          console.log('✓ ONLYOFFICE API script loaded');
          // Check if DocsAPI is available
          setTimeout(() => {
            if ((window as any).DocsAPI) {
              console.log('✓ DocsAPI is available');
              setDetails((prev) => ({
                ...prev,
                apiScriptLoaded: 'OK',
                docsApiAvailable: 'YES',
              }));
              setStatus('success');
              setMessage('✓ Всё работает! ONLYOFFICE готов к использованию.');
            } else {
              console.error('✗ DocsAPI is not available after script load');
              setDetails((prev) => ({
                ...prev,
                apiScriptLoaded: 'OK',
                docsApiAvailable: 'NO - Script loaded but DocsAPI not available',
              }));
              setStatus('error');
              setMessage('✗ ONLYOFFICE скрипт загрузился, но DocsAPI не доступен');
            }
          }, 1000);
        };

        script.onerror = () => {
          console.error('✗ Failed to load ONLYOFFICE API script');
          setDetails((prev) => ({
            ...prev,
            apiScriptLoaded: 'FAILED',
            error: 'Script loading failed',
          }));
          setStatus('error');
          setMessage(`✗ Не удалось загрузить ONLYOFFICE API с ${scriptUrl}`);
        };

        document.head.appendChild(script);
      } else if ((window as any).DocsAPI) {
        setDetails((prev) => ({
          ...prev,
          apiScriptLoaded: 'Already loaded',
          docsApiAvailable: 'YES',
        }));
        setStatus('success');
        setMessage('✓ Всё работает! ONLYOFFICE готов к использованию.');
      }
    } catch (error) {
      console.error('Diagnostic error:', error);
      setStatus('error');
      setMessage(`✗ ${error instanceof Error ? error.message : 'Unknown error'}`);
      setDetails((prev) => ({
        ...prev,
        error: error instanceof Error ? error.message : String(error),
      }));
    }
  };

  useEffect(() => {
    runDiagnostics();
  }, [documentServerUrl]);

  return (
    <Card
      title="ONLYOFFICE Document Server - Диагностика"
      style={{ marginBottom: 16 }}
      extra={
        <Button onClick={runDiagnostics} loading={status === 'checking'}>
          Переcheck
        </Button>
      }
    >
      <Space direction="vertical" style={{ width: '100%' }} size="large">
        {/* Status Alert */}
        <Alert
          message={message}
          type={status === 'success' ? 'success' : status === 'checking' ? 'info' : 'error'}
          showIcon
          icon={
            status === 'checking' ? (
              <LoadingOutlined />
            ) : status === 'success' ? (
              <CheckCircleOutlined />
            ) : (
              <CloseCircleOutlined />
            )
          }
        />

        {/* Basic Info */}
        <div>
          <h4>Параметры подключения:</h4>
          <p>
            <strong>Document Server URL:</strong> {documentServerUrl}
          </p>
          <p>
            <strong>API Script URL:</strong> {documentServerUrl}/web-apps/apps/api/documents/api.js
          </p>
        </div>

        {/* Status Details */}
        {Object.keys(details).length > 0 && (
          <div>
            <h4>Результаты проверки:</h4>
            <div
              style={{
                background: '#f5f5f5',
                padding: 12,
                borderRadius: 4,
                fontFamily: 'monospace',
                fontSize: 12,
                maxHeight: 200,
                overflow: 'auto',
              }}
            >
              {Object.entries(details).map(([key, value]) => (
                <div key={key} style={{ marginBottom: 8 }}>
                  <strong>{key}:</strong>{' '}
                  {typeof value === 'object' ? JSON.stringify(value, null, 2) : String(value)}
                </div>
              ))}
            </div>
          </div>
        )}

        {/* Troubleshooting */}
        {status === 'error' && (
          <Alert
            message="Возможные решения:"
            description={
              <ul style={{ marginBottom: 0 }}>
                <li>Проверьте, что ONLYOFFICE Document Server запущен: docker ps</li>
                <li>Проверьте, что сервер доступен по адресу: {documentServerUrl}</li>
                <li>
                  Откройте в браузере: <code>{documentServerUrl}/healthcheck</code>
                </li>
                <li>Проверьте консоль браузера (F12) для деталей ошибки</li>
                <li>Убедитесь, что переменная окружения VITE_ONLYOFFICE_URL установлена</li>
              </ul>
            }
            type="warning"
          />
        )}

        {/* Success Message */}
        {status === 'success' && (
          <Alert
            message="Вы можете теперь использовать ONLYOFFICE для просмотра и редактирования документов"
            type="success"
          />
        )}
      </Space>
    </Card>
  );
}

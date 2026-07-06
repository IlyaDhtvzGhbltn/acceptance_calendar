import { Layout } from 'antd';
import OnlyOfficeDiagnostics from '../components/attachments/OnlyOfficeDiagnostics';

export default function DiagnosticsPage() {
  const documentServerUrl = import.meta.env.VITE_ONLYOFFICE_URL || 'http://localhost:8080';

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Layout.Content style={{ padding: '24px' }}>
        <div style={{ maxWidth: 800, margin: '0 auto' }}>
          <h1>ONLYOFFICE Диагностика</h1>
          <p style={{ marginBottom: 24, color: '#666' }}>
            Эта страница помогает диагностировать проблемы с подключением к ONLYOFFICE Document Server
          </p>
          <OnlyOfficeDiagnostics documentServerUrl={documentServerUrl} />

          <div style={{ marginTop: 40, padding: 20, background: '#f9f9f9', borderRadius: 4 }}>
            <h3>Информация о конфигурации:</h3>
            <p>
              <strong>VITE_ONLYOFFICE_URL:</strong> {documentServerUrl}
            </p>

            <h4>Что проверяется:</h4>
            <ol>
              <li>Доступность Document Server (healthcheck)</li>
              <li>Доступность API скрипта</li>
              <li>Загрузка ONLYOFFICE API в браузер</li>
              <li>Наличие DocsAPI объекта</li>
            </ol>

            <h4>Если что-то не работает:</h4>
            <ul>
              <li>Откройте консоль браузера (F12 → Console)</li>
              <li>
                Проверьте логи Docker контейнера:
                <code style={{ display: 'block', background: '#fff', padding: 8, margin: '8px 0' }}>
                  docker logs onlyoffice-ds
                </code>
              </li>
              <li>
                Проверьте доступность сервера:
                <code style={{ display: 'block', background: '#fff', padding: 8, margin: '8px 0' }}>
                  curl {documentServerUrl}/healthcheck
                </code>
              </li>
              <li>Убедитесь что контейнер запущен: docker ps</li>
            </ul>
          </div>
        </div>
      </Layout.Content>
    </Layout>
  );
}

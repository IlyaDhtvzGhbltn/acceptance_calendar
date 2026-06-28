import { useState } from 'react';
import { Typography, Card, Row, Col, Statistic, Table, DatePicker, Space, Spin, Result, Button, App } from 'antd';
import { DownloadOutlined } from '@ant-design/icons';
import type { Dayjs } from 'dayjs';
import { useReport } from '../hooks/useReports';
import { exportReport } from '../api/reports';
import { saveBlob } from '../utils/downloadFile';
import { formatDate } from '../utils/dateUtils';
import { contractStatusLabels, contractKindLabels, userRoleLabels } from '../constants/labels';
import DistributionList from '../components/reports/DistributionList';
import PageHeader from '../components/common/PageHeader';
import type { WeeklyTaskCount } from '../api/types';

const { Title } = Typography;
const { RangePicker } = DatePicker;

export default function ReportsPage() {
  const { message } = App.useApp();
  const [dateRange, setDateRange] = useState<[Dayjs, Dayjs] | null>(null);
  const [exporting, setExporting] = useState(false);

  const dateFrom = dateRange?.[0]?.format('YYYY-MM-DD');
  const dateTo = dateRange?.[1]?.format('YYYY-MM-DD');

  const { data, isLoading, error } = useReport({ dateFrom, dateTo });

  const handleExport = async () => {
    setExporting(true);
    try {
      const blob = await exportReport({ dateFrom, dateTo });
      saveBlob(blob, `report${dateFrom ? `_${dateFrom}` : ''}${dateTo ? `_${dateTo}` : ''}.xlsx`);
    } catch (err: unknown) {
      let msg = 'Ошибка при экспорте отчёта';
      const axiosErr = err as { response?: { data?: Blob } };
      if (axiosErr?.response?.data instanceof Blob) {
        try {
          const text = await axiosErr.response.data.text();
          const json = JSON.parse(text);
          msg = json?.error?.message || msg;
        } catch { /* тело не разобралось — оставляем общий текст */ }
      }
      message.error(msg);
    } finally {
      setExporting(false);
    }
  };
  const report = data?.data;

  if (error) {
    return <Result status="error" title="Ошибка загрузки" subTitle="Не удалось загрузить отчёт" />;
  }

  const weekColumns = [
    {
      title: 'Неделя',
      dataIndex: 'weekStart',
      key: 'weekStart',
      render: (val: string) => formatDate(val),
    },
    {
      title: 'Количество задач',
      dataIndex: 'count',
      key: 'count',
    },
  ];

  return (
    <div>
      <PageHeader title="Отчёты" breadcrumb={[{ title: 'Отчёты' }]} />

      <Space style={{ marginBottom: 24 }}>
        <RangePicker
          onChange={(dates) => setDateRange(dates as [Dayjs, Dayjs] | null)}
          format="DD.MM.YYYY"
        />
        <Button
          icon={<DownloadOutlined />}
          onClick={handleExport}
          loading={exporting}
        >
          Экспорт в Excel
        </Button>
      </Space>

      {isLoading ? (
        <Spin size="large" style={{ display: 'block', marginTop: 48, textAlign: 'center' }} />
      ) : report ? (
        <>
          <Title level={5}>Ключевые показатели</Title>
          <Row gutter={[16, 16]} style={{ marginBottom: 24 }}>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic title="Среднее кол-во доработок" value={report.avgReworkRounds} precision={1} />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic
                  title="Средняя длительность задачи (дни)"
                  value={report.avgTaskDurationDays}
                  precision={1}
                />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic title="Просроченные этапы" value={report.overduePlannedDateCount} />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic title="Доля задач с ПСИ (%)" value={report.psiTaskSharePercent} precision={1} />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic title="Допоказы ПСИ" value={report.psiReshowCount} />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic
                  title="Мелкие замечания (устранено / всего)"
                  value={report.resolvedMinorCommentCount}
                  suffix={`/ ${report.minorCommentCount}`}
                />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic
                  title="Среднее время устранения (дни)"
                  value={report.avgMinorResolutionDays}
                  precision={1}
                />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic
                  title="Соблюдение дедлайнов (%)"
                  value={report.deadlineCompliancePercent}
                  precision={1}
                />
              </Card>
            </Col>
            <Col xs={24} sm={12} lg={8}>
              <Card>
                <Statistic title="Просрочено подзадач" value={report.subTasksOverdue} />
              </Card>
            </Col>
          </Row>

          <Title level={5}>Распределения</Title>
          <Row gutter={[16, 16]} style={{ marginBottom: 24 }}>
            <Col xs={24} lg={12}>
              <Card>
                <DistributionList
                  title="Контракты по статусу"
                  data={report.contractsByStatus}
                  labelMap={contractStatusLabels}
                />
              </Card>
            </Col>
            <Col xs={24} lg={12}>
              <Card>
                <DistributionList
                  title="Контракты по типу"
                  data={report.contractsByKind}
                  labelMap={contractKindLabels}
                />
              </Card>
            </Col>
            <Col xs={24} lg={12}>
              <Card>
                <DistributionList title="Замечания по исполнителям" data={report.commentsByAssignee} />
              </Card>
            </Col>
            <Col xs={24} lg={12}>
              <Card>
                <DistributionList
                  title="Снятые замечания (нелегитимные)"
                  data={report.dismissedCommentsByRole}
                  labelMap={userRoleLabels}
                />
              </Card>
            </Col>
          </Row>

          <Title level={5}>Задачи по неделям</Title>
          <Table<WeeklyTaskCount>
            columns={weekColumns}
            dataSource={report.tasksPerWeek ?? []}
            rowKey="weekStart"
            pagination={false}
          />
        </>
      ) : null}
    </div>
  );
}

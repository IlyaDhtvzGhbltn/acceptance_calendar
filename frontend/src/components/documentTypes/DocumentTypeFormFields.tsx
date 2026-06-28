import { Form, Input, InputNumber, Switch, Checkbox, Divider } from 'antd';
import { contractKindLabels, subTaskRoleLabels } from '../../constants/labels';

// Общие поля формы справочника документов — переиспользуются в модалках создания и редактирования.
export default function DocumentTypeFormFields() {
  return (
    <>
      <Form.Item name="name" label="Наименование" rules={[{ required: true, message: 'Введите наименование' }]}>
        <Input.TextArea autoSize={{ minRows: 1, maxRows: 4 }} maxLength={1000} showCount />
      </Form.Item>
      <Form.Item name="orderNumber" label="Порядок" rules={[{ required: true, message: 'Укажите порядок' }]}>
        <InputNumber min={0} style={{ width: '100%' }} />
      </Form.Item>
      <Form.Item name="isActive" label="Активен" valuePropName="checked">
        <Switch />
      </Form.Item>

      <Divider style={{ margin: '8px 0' }}>Применимость по типу ГК</Divider>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8, marginBottom: 12 }}>
        <Form.Item name="usedInModernization" valuePropName="checked" noStyle>
          <Checkbox>{contractKindLabels.Modernization}</Checkbox>
        </Form.Item>
        <Form.Item name="usedInMaintenance" valuePropName="checked" noStyle>
          <Checkbox>{contractKindLabels.Maintenance}</Checkbox>
        </Form.Item>
        <Form.Item name="usedInMaintenanceAdaptive" valuePropName="checked" noStyle>
          <Checkbox>{contractKindLabels.MaintenanceAdaptive}</Checkbox>
        </Form.Item>
      </div>

      <Divider style={{ margin: '8px 0' }}>Требуется для роли</Divider>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
        <Form.Item name="requiredForAnalyst" valuePropName="checked" noStyle>
          <Checkbox>{subTaskRoleLabels.Analyst}</Checkbox>
        </Form.Item>
        <Form.Item name="requiredForSre" valuePropName="checked" noStyle>
          <Checkbox>{subTaskRoleLabels.SRE}</Checkbox>
        </Form.Item>
        <Form.Item name="requiredForReleaseManager" valuePropName="checked" noStyle>
          <Checkbox>{subTaskRoleLabels.ReleaseManager}</Checkbox>
        </Form.Item>
      </div>
    </>
  );
}

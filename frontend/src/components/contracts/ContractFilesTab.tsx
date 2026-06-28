import { useMemo, useState } from 'react';
import type { Key } from 'react';
import { Tree, Spin, Button, Space, Empty, App } from 'antd';
import { DownloadOutlined } from '@ant-design/icons';
import type { DataNode } from 'antd/es/tree';
import { useContractFiles } from '../../hooks/useContracts';
import { downloadFile } from '../../utils/downloadFile';
import { buildContractFilesTree, type FileTreeNode } from './buildContractFilesTree';
import FilesDownloadToolbar from '../attachments/FilesDownloadToolbar';
import type { DownloadItem } from '../../hooks/useBulkDownload';

interface ContractFilesTabProps {
  contractId: string;
}

const FILE_KEY_PREFIX = 'file:';

// Плоский список файлов-листьев дерева — для «Скачать всё» и сопоставления отмеченных ключей.
function collectFiles(nodes: FileTreeNode[]): DownloadItem[] {
  const out: DownloadItem[] = [];
  const walk = (n: FileTreeNode) => {
    if (n.fileId) out.push({ id: n.fileId, name: n.fileName ?? n.title });
    n.children?.forEach(walk);
  };
  nodes.forEach(walk);
  return out;
}

// Дерево всех файлов ГК: на каком этапе и в каком круге доработки какие документы добавлены.
// Чекбоксы (checkable) позволяют отметить файлы/узлы и скачать выборку одной кнопкой.
export default function ContractFilesTab({ contractId }: ContractFilesTabProps) {
  const { message } = App.useApp();
  const { data, isLoading } = useContractFiles(contractId);

  const tree = useMemo(() => (data?.data ? buildContractFilesTree(data.data) : []), [data]);
  const allFiles = useMemo(() => collectFiles(tree), [tree]);
  const fileById = useMemo(() => new Map(allFiles.map((f) => [f.id, f])), [allFiles]);

  const [checkedKeys, setCheckedKeys] = useState<string[]>([]);
  const selectedFiles = checkedKeys
    .filter((k) => k.startsWith(FILE_KEY_PREFIX))
    .map((k) => fileById.get(k.slice(FILE_KEY_PREFIX.length)))
    .filter((f): f is DownloadItem => !!f);

  const handleDownload = async (fileId: string, name: string) => {
    try {
      await downloadFile(fileId, name);
    } catch {
      message.error('Ошибка скачивания файла');
    }
  };

  const toDataNode = (node: FileTreeNode): DataNode => ({
    key: node.key,
    title: node.fileId ? (
      <Space>
        <span>{node.title}</span>
        <Button
          type="link"
          size="small"
          icon={<DownloadOutlined />}
          onClick={() => handleDownload(node.fileId!, node.fileName ?? node.title)}
        >
          Скачать
        </Button>
      </Space>
    ) : (
      node.title
    ),
    children: node.children?.map(toDataNode),
  });

  if (isLoading) return <Spin />;

  const treeData = tree.map(toDataNode);
  const isEmpty = treeData.every((n) => !n.children || n.children.length === 0);

  if (treeData.length === 0 || isEmpty) {
    return <Empty description="Файлы по контракту не загружены" />;
  }

  return (
    <>
      <FilesDownloadToolbar allFiles={allFiles} selectedFiles={selectedFiles} />
      <Tree
        checkable
        selectable={false}
        showLine
        defaultExpandAll
        treeData={treeData}
        checkedKeys={checkedKeys}
        onCheck={(checked) =>
          setCheckedKeys(((Array.isArray(checked) ? checked : checked.checked) as Key[]).map(String))
        }
      />
    </>
  );
}

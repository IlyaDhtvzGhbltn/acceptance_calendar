import { Fragment, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Modal, Input, Spin, Grid, theme } from 'antd';
import type { InputRef } from 'antd';
import { SearchOutlined } from '@ant-design/icons';
import { useDebouncedValue } from '../../hooks/useDebouncedValue';
import { useGlobalSearch } from '../../hooks/useGlobalSearch';
import TaskStatusTag from '../tasks/TaskStatusTag';

const isMac = typeof navigator !== 'undefined' && /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent);
const HOTKEY_HINT = isMac ? '⌘K' : 'Ctrl K';

interface Hit {
  key: string;
  group: string;
  title: string;
  subtitle: string;
  status: string | null;
  path: string;
}

// Глобальный поиск шапки в стиле командной палитры (⌘K): триггер + модалка с группами «Контракты»/«Задачи».
export default function GlobalSearch() {
  const navigate = useNavigate();
  const { token } = theme.useToken();
  const screens = Grid.useBreakpoint();
  // На стартовом кадре breakpoints = {} → не схлопываем (десктоп по умолчанию, без мигания иконкой).
  const compact = screens.md === false;

  const [open, setOpen] = useState(false);
  const [term, setTerm] = useState('');
  const [activeIndex, setActiveIndex] = useState(0);
  const [hovered, setHovered] = useState(false);
  const inputRef = useRef<InputRef>(null);

  const debounced = useDebouncedValue(term, 250);
  const { data, isFetching } = useGlobalSearch(debounced);

  // Открытие по ⌘K / Ctrl+K из любого места приложения.
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setOpen(true);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  const contracts = data?.data?.contracts ?? [];
  const tasks = data?.data?.tasks ?? [];
  const hits: Hit[] = [
    ...contracts.map((c) => ({
      key: `c-${c.id}`, group: 'Контракты', title: c.number, subtitle: c.systemName, status: null, path: `/contracts/${c.id}`,
    })),
    ...tasks.map((t) => ({
      key: `t-${t.id}`, group: 'Задачи', title: t.contractNumber, subtitle: t.stageName, status: t.status, path: `/tasks/${t.id}`,
    })),
  ];

  const close = () => {
    setOpen(false);
    setTerm('');
    setActiveIndex(0);
  };

  const select = (path: string) => {
    navigate(path);
    close();
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setActiveIndex((i) => Math.min(i + 1, hits.length - 1));
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setActiveIndex((i) => Math.max(i - 1, 0));
    } else if (e.key === 'Enter') {
      const hit = hits[activeIndex];
      if (hit) select(hit.path);
    }
  };

  const ready = debounced.trim().length >= 2;

  return (
    <>
      <button
        type="button"
        onClick={() => setOpen(true)}
        onMouseEnter={() => setHovered(true)}
        onMouseLeave={() => setHovered(false)}
        aria-label="Поиск"
        style={{
          display: 'flex',
          alignItems: 'center',
          gap: 8,
          height: 36,
          padding: compact ? 0 : '0 12px',
          width: compact ? 36 : undefined,
          flex: compact ? '0 0 auto' : '0 1 360px',
          minWidth: 0,
          justifyContent: 'center',
          background: hovered ? token.colorFillSecondary : token.colorFillTertiary,
          border: `1px solid ${hovered ? token.colorPrimary : token.colorBorderSecondary}`,
          borderRadius: token.borderRadius,
          color: token.colorTextDescription,
          cursor: 'pointer',
          transition: 'border-color 0.2s, background 0.2s',
        }}
      >
        <SearchOutlined />
        {!compact && (
          <>
            <span style={{ flex: 1, textAlign: 'left', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
              Поиск по контрактам и задачам…
            </span>
            <span
              style={{
                fontSize: 11,
                border: `1px solid ${token.colorBorder}`,
                borderRadius: 4,
                padding: '0 6px',
                color: token.colorTextQuaternary,
              }}
            >
              {HOTKEY_HINT}
            </span>
          </>
        )}
      </button>

      <Modal
        open={open}
        onCancel={close}
        footer={null}
        title={null}
        width={560}
        styles={{ body: { paddingTop: 12 } }}
        afterOpenChange={(o) => o && inputRef.current?.focus()}
      >
        <Input
          ref={inputRef}
          size="large"
          allowClear
          prefix={<SearchOutlined style={{ color: token.colorTextDescription }} />}
          placeholder="Поиск по контрактам и задачам…"
          value={term}
          onChange={(e) => {
            setTerm(e.target.value);
            setActiveIndex(0);
          }}
          onKeyDown={handleKeyDown}
        />

        <div style={{ marginTop: 12, maxHeight: 360, overflowY: 'auto' }}>
          {!ready ? (
            <div style={{ padding: '24px 8px', textAlign: 'center', color: token.colorTextDescription, fontSize: 13 }}>
              Введите минимум 2 символа
            </div>
          ) : isFetching && hits.length === 0 ? (
            <div style={{ padding: 24, textAlign: 'center' }}>
              <Spin />
            </div>
          ) : hits.length === 0 ? (
            <div style={{ padding: '24px 8px', textAlign: 'center', color: token.colorTextDescription, fontSize: 13 }}>
              Ничего не найдено
            </div>
          ) : (
            hits.map((hit, idx) => {
              const showLabel = idx === 0 || hits[idx - 1].group !== hit.group;
              const active = idx === activeIndex;
              return (
                <Fragment key={hit.key}>
                  {showLabel && (
                    <div
                      style={{
                        padding: '8px 8px 4px',
                        fontSize: 12,
                        fontWeight: 600,
                        color: token.colorTextDescription,
                      }}
                    >
                      {hit.group}
                    </div>
                  )}
                  <div
                    onClick={() => select(hit.path)}
                    onMouseEnter={() => setActiveIndex(idx)}
                    style={{
                      display: 'flex',
                      alignItems: 'center',
                      gap: 10,
                      padding: '8px 10px',
                      borderRadius: token.borderRadius,
                      cursor: 'pointer',
                      background: active ? token.colorFillSecondary : undefined,
                    }}
                  >
                    <span style={{ fontWeight: 600, fontSize: 13, flex: 'none' }}>{hit.title}</span>
                    <span
                      style={{
                        flex: 1,
                        minWidth: 0,
                        color: token.colorTextDescription,
                        fontSize: 13,
                        whiteSpace: 'nowrap',
                        overflow: 'hidden',
                        textOverflow: 'ellipsis',
                      }}
                    >
                      {hit.subtitle}
                    </span>
                    {hit.status && <TaskStatusTag status={hit.status} />}
                  </div>
                </Fragment>
              );
            })
          )}
        </div>
      </Modal>
    </>
  );
}

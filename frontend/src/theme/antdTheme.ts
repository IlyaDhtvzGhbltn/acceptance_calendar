import type { ThemeConfig } from 'antd';
import { brand, neutral, sidebar, status, fontStack } from './tokens';

// Тема приложения. Собирается из токенов (tokens.ts) — единственного источника палитры.
// Подключается один раз в App.tsx через <ConfigProvider theme={antdTheme}>.
export const antdTheme: ThemeConfig = {
  token: {
    colorPrimary: brand.green500,
    colorPrimaryHover: brand.greenHover,
    colorPrimaryActive: brand.green600,

    colorLink: brand.green700,
    colorLinkHover: brand.green500,
    colorLinkActive: brand.green600,

    colorSuccess: brand.green700,
    colorInfo: status.blue,
    colorWarning: status.amber,
    colorError: status.red,

    colorTextBase: neutral.ink,
    colorText: neutral.ink, // явный чёрный: иначе AntD подмешивает alpha 0.88 → зеленоватый #36443d
    colorBgLayout: neutral.bgLayout,
    colorBgContainer: neutral.bgContainer,
    colorBorder: neutral.border,
    colorBorderSecondary: neutral.borderSoft,

    borderRadius: 6,
    borderRadiusLG: 8,

    fontFamily: fontStack,

    // Мягкие нейтральные тени с зелёным подтоном вместо синевато-серых дефолтов.
    boxShadow: '0 1px 2px rgba(16, 42, 26, 0.06), 0 2px 8px rgba(16, 42, 26, 0.04)',
    boxShadowSecondary: '0 4px 16px rgba(16, 42, 26, 0.08)',
  },
  components: {
    Layout: {
      siderBg: sidebar.bg,
      triggerBg: sidebar.bgTrigger,
      triggerColor: sidebar.itemColor,
      headerBg: neutral.bgContainer,
      bodyBg: neutral.bgLayout,
    },
    Menu: {
      darkItemBg: sidebar.bg,
      darkSubMenuItemBg: sidebar.bgTrigger,
      darkItemColor: sidebar.itemColor,
      darkItemHoverColor: sidebar.itemHover,
      darkItemHoverBg: sidebar.itemHoverBg,
      darkItemSelectedBg: sidebar.itemSelectedBg,
      darkItemSelectedColor: sidebar.itemSelectedColor,
    },
    Button: {
      primaryShadow: 'none',
    },
    Card: {
      borderRadiusLG: 10,
    },
    Table: {
      headerBg: neutral.tableHeader,
      headerColor: neutral.ink,
      rowHoverBg: brand.green50,
      borderColor: neutral.borderSoft,
    },
    Tabs: {
      itemSelectedColor: brand.green700,
      itemHoverColor: brand.green500,
      inkBarColor: brand.green500,
    },
  },
};

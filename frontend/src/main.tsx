import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import dayjs from 'dayjs'
import isSameOrAfter from 'dayjs/plugin/isSameOrAfter'
import './stores/authStore'
import '@fontsource-variable/inter'
import './index.css'
import App from './App.tsx'

dayjs.extend(isSameOrAfter)

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)

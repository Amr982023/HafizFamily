import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App';
import { installMockApi } from './api/mock';
import './styles/tokens.css';
import './styles/app.css';

if (import.meta.env.VITE_DEMO === '1') installMockApi();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);

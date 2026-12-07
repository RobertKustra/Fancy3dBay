import Alert from '@mui/material/Alert'
import CssBaseline from '@mui/material/CssBaseline'
import { ThemeProvider, createTheme } from '@mui/material/styles'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { AuthProvider } from 'react-oidc-context'
import { BrowserRouter } from 'react-router'
import { ApiProvider } from './api/ApiProvider'
import App from './App.tsx'
import { oidcConfig } from './auth/oidc'
import './index.css'

const theme = createTheme()
const queryClient = new QueryClient({ defaultOptions: { queries: { retry: 1, refetchOnWindowFocus: false } } })

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider theme={theme}>
      <CssBaseline />
      {oidcConfig.authority ? (
        <QueryClientProvider client={queryClient}>
          <AuthProvider {...oidcConfig}>
            <ApiProvider>
              <BrowserRouter>
                <App />
              </BrowserRouter>
            </ApiProvider>
          </AuthProvider>
        </QueryClientProvider>
      ) : (
        <Alert severity="error">The sign-in provider is not configured (OIDC_AUTHORITY is empty).</Alert>
      )}
    </ThemeProvider>
  </StrictMode>,
)

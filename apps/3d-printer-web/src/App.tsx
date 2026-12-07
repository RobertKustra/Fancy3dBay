import { Navigate, Route, Routes } from 'react-router'
import { useAuth } from 'react-oidc-context'
import { RequireAuth, RequireOperator } from './auth/RequireAuth'
import { isOperator } from './auth/roles'
import { Layout } from './components/Layout'
import { CustomersPage } from './pages/CustomersPage'
import { MyJobsPage } from './pages/MyJobsPage'
import { QueuePage } from './pages/QueuePage'

function HomeRedirect() {
  const auth = useAuth()
  return <Navigate to={isOperator(auth.user?.access_token) ? '/operator/queue' : '/jobs'} replace />
}

function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route
          index
          element={
            <RequireAuth>
              <HomeRedirect />
            </RequireAuth>
          }
        />
        <Route
          path="jobs"
          element={
            <RequireAuth>
              <MyJobsPage />
            </RequireAuth>
          }
        />
        <Route
          path="operator/queue"
          element={
            <RequireAuth>
              <RequireOperator>
                <QueuePage />
              </RequireOperator>
            </RequireAuth>
          }
        />
        <Route
          path="operator/customers"
          element={
            <RequireAuth>
              <RequireOperator>
                <CustomersPage />
              </RequireOperator>
            </RequireAuth>
          }
        />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}

export default App

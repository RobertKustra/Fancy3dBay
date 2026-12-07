import AppBar from '@mui/material/AppBar'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Container from '@mui/material/Container'
import Toolbar from '@mui/material/Toolbar'
import Typography from '@mui/material/Typography'
import { useAuth } from 'react-oidc-context'
import { Link, Outlet } from 'react-router'
import { isOperator } from '../auth/roles'

export function Layout() {
  const auth = useAuth()
  const operator = isOperator(auth.user?.access_token)

  return (
    <>
      <AppBar position="static">
        <Toolbar sx={{ gap: 1 }}>
          <Typography variant="h6" component={Link} to="/" sx={{ color: 'inherit', textDecoration: 'none', mr: 2 }}>
            Fancy3DBay
          </Typography>
          {auth.isAuthenticated && !operator && (
            <Button color="inherit" component={Link} to="/jobs">
              My models
            </Button>
          )}
          {operator && (
            <>
              <Button color="inherit" component={Link} to="/operator/queue">
                Queue
              </Button>
              <Button color="inherit" component={Link} to="/operator/customers">
                Customers
              </Button>
            </>
          )}
          <Box sx={{ flexGrow: 1 }} />
          {auth.isAuthenticated && (
            <>
              <Typography variant="body2">{auth.user?.profile.name ?? auth.user?.profile.email}</Typography>
              <Button color="inherit" onClick={() => void auth.signoutRedirect()}>
                Sign out
              </Button>
            </>
          )}
        </Toolbar>
      </AppBar>
      <Container sx={{ py: 3 }}>
        <Outlet />
      </Container>
    </>
  )
}

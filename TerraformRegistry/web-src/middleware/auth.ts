import { loginRouteFor } from '~/utils/returnPath'

export default defineNuxtRouteMiddleware((to) => {
  const { isAuthenticated } = useAuth()
  
  if (!isAuthenticated.value) {
    return navigateTo(loginRouteFor(to.fullPath))
  }
})

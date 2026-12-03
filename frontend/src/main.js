import { createApp } from 'vue'

import App from './App.vue'
import router from './router.js'
import './assets/base.css'
import { clearSession } from './services/auth.js'

window.addEventListener('risk-tasks:session-ended', () => {
  clearSession()
  if (router.currentRoute.value.name !== 'login') void router.replace({ name: 'login' })
})

const app = createApp(App)
app.use(router)
app.mount('#app')

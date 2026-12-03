import { createRouter, createWebHistory } from 'vue-router'

import TaskList from './pages/TaskList.vue'
import TaskNew from './pages/TaskNew.vue'
import TaskDetails from './pages/TaskDetails.vue'
import LoginView from './views/LoginView.vue'
import { currentUser, restoreSession } from './services/auth.js'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'tasks', component: TaskList },
    { path: '/new', name: 'task-new', component: TaskNew, meta: { role: 'Analyst' } },
    { path: '/tasks/:id(\\d+)', name: 'task-details', component: TaskDetails },
    { path: '/login', name: 'login', component: LoginView },
  ],
})

router.beforeEach(async (to) => {
  await restoreSession()
  const user = currentUser.value
  if (!user && to.name !== 'login') return { name: 'login' }
  if (user && (to.name === 'login' || (to.meta.role && to.meta.role !== user.role))) {
    return { name: 'tasks' }
  }
})

export default router

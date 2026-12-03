<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { errorMessage } from '../api/client.js'
import { currentUser, logout } from '../services/auth.js'

const router = useRouter()
const pending = ref(false)
const errorText = ref('')
const roleLabels = {
  Analyst: 'Аналитик ИБ',
  Coordinator: 'Координатор',
  SysAdmin: 'Системный администратор',
}

async function signOut() {
  pending.value = true
  errorText.value = ''
  try {
    await logout()
    await router.replace({ name: 'login' })
  } catch (error) {
    errorText.value = errorMessage(error)
  } finally {
    pending.value = false
  }
}
</script>

<template>
  <header class="app-header">
    <p class="app-title">Риски сервисных учётных записей AD</p>
    <nav v-if="currentUser" aria-label="Разделы">
      <span class="user">{{ currentUser.fullName }} · {{ roleLabels[currentUser.role] }}</span>
      <router-link to="/">Задачи</router-link>
      <router-link v-if="currentUser.role === 'Analyst'" to="/new">Создать задачу</router-link>
      <button type="button" :disabled="pending" @click="signOut">Выйти</button>
    </nav>
    <p v-if="errorText" class="error" role="alert">{{ errorText }}</p>
  </header>
</template>

<style scoped>
.app-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 12px;
  margin-bottom: 20px;
  border-bottom: 1px solid #d9dee5;
}

.app-title {
  margin: 0;
  font-weight: 600;
}

nav {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.user { font-size: 0.9rem; }

a {
  padding: 6px 14px;
  color: #4f5bd5;
  text-decoration: none;
  border: 1px solid #4f5bd5;
  border-radius: 6px;
}

a[aria-current='page'] {
  color: #fff;
  background: #4f5bd5;
}
</style>

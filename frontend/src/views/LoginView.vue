<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { ApiError, errorMessage } from '../api/client.js'
import { login } from '../services/auth.js'

const router = useRouter()
const form = ref({ login: '', password: '' })
const pending = ref(false)
const errorText = ref('')

async function submit() {
  if (pending.value) return
  pending.value = true
  errorText.value = ''
  try {
    await login(form.value)
    await router.replace({ name: 'tasks' })
  } catch (error) {
    errorText.value = error instanceof ApiError && error.status === 401
      ? 'Неверный логин или пароль.'
      : errorMessage(error)
  } finally {
    form.value.password = ''
    pending.value = false
  }
}
</script>

<template>
  <main aria-labelledby="login-heading">
    <h1 id="login-heading">Вход</h1>
    <form class="form" @submit.prevent="submit">
      <label for="login">Логин</label>
      <input id="login" v-model.trim="form.login" autocomplete="username" maxlength="50" required />

      <label for="password">Пароль</label>
      <input id="password" v-model="form.password" type="password" autocomplete="current-password"
        maxlength="128" required />

      <button type="submit" :disabled="pending">{{ pending ? 'Входим…' : 'Войти' }}</button>
      <p v-if="errorText" class="error" role="alert">{{ errorText }}</p>
    </form>
  </main>
</template>

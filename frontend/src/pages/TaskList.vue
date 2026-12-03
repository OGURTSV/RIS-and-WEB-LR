<script setup>
import { ref, onMounted, onUnmounted } from 'vue'

import TaskTable from '../components/TaskTable.vue'
import { getTasks } from '../api/tasks.js'
import { errorMessage } from '../api/client.js'
import { currentUser } from '../services/auth.js'
import { statusLabels } from '../labels.js'
import { items } from '../tasksStore.js'

// Одно поле состояния: 'loading' | 'empty' | 'data' | 'error'.
// В шаблоне ровно одна ветка v-if, поэтому загрузка, таблица и ошибка
// никогда не видны одновременно.
const state = ref('loading')
const loadError = ref('')
const filters = ref({ status: '', overdue: false })
let requestNumber = 0

async function load() {
  const number = ++requestNumber
  state.value = 'loading'
  try {
    const tasks = await getTasks(filters.value)
    if (number !== requestNumber) return
    items.value = tasks
    state.value = tasks.length > 0 ? 'data' : 'empty'
  } catch (error) {
    if (number !== requestNumber) return
    loadError.value = errorMessage(error)
    state.value = 'error'
  }
}

onUnmounted(() => {
  requestNumber++
  items.value = []
})

// Загружаем список каждый раз при открытии страницы «/»
onMounted(load)
</script>

<template>
  <main aria-labelledby="list-heading">
    <h1 id="list-heading">Задачи по устранению рисков</h1>
    <form v-if="currentUser?.role === 'Coordinator'" class="filters" @submit.prevent="load">
      <label for="status-filter">Статус</label>
      <select id="status-filter" v-model="filters.status">
        <option value="">Все</option>
        <option v-for="(label, code) in statusLabels" :key="code" :value="code">{{ label }}</option>
      </select>
      <label><input v-model="filters.overdue" type="checkbox" /> Только просроченные</label>
      <button type="submit" :disabled="state === 'loading'">Применить</button>
    </form>

    <p v-if="state === 'loading'" class="state" role="status">Загружаем задачи…</p>

    <div v-else-if="state === 'error'" class="state state--error" role="alert">
      <p>Не удалось загрузить задачи. {{ loadError }}</p>
      <button type="button" @click="load">Повторить</button>
    </div>

    <p v-else-if="state === 'empty'" class="state">
      Задач пока нет. <router-link v-if="currentUser?.role === 'Analyst'" to="/new">Создать первую задачу</router-link>
    </p>

    <!-- state === 'data': массив из tasksStore.js передаём таблице через prop -->
    <TaskTable v-else :items="items" />
  </main>
</template>

<style scoped>
.filters { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; margin-bottom: 16px; }

.state {
  padding: 16px;
  color: #52606d;
  background: #f5f7fa;
  border-radius: 6px;
}

.state p {
  margin: 0 0 10px;
}

.state--error {
  color: #b91c1c;
  background: #fdecec;
}
</style>

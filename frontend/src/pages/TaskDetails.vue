<script setup>
import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import TaskActions from '../components/TaskActions.vue'
import { errorMessage } from '../api/client.js'
import { getTask } from '../api/tasks.js'
import { statusLabels } from '../labels.js'

const route = useRoute()
const task = ref(null)
const errorText = ref('')

function updateTask(updated) {
  if (updated.id === Number(route.params.id)) task.value = updated
}

watch(() => route.params.id, async (id, _, onCleanup) => {
  let active = true
  onCleanup(() => { active = false })
  task.value = null
  errorText.value = ''
  try {
    const result = await getTask(id)
    if (active) task.value = result
  } catch (error) {
    if (active) errorText.value = errorMessage(error)
  }
}, { immediate: true })
</script>

<template>
  <main>
    <router-link to="/">К списку задач</router-link>
    <p v-if="errorText" class="error" role="alert">{{ errorText }}</p>
    <p v-else-if="!task" role="status">Загружаем задачу…</p>
    <article v-else>
      <h1>{{ task.number }} · {{ task.title }}</h1>
      <dl>
        <dt>ID задачи</dt><dd>{{ task.id }}</dd>
        <dt>Учётная запись</dt><dd>{{ task.serviceAccountName }}</dd>
        <dt>Статус</dt><dd>{{ statusLabels[task.status] }}</dd>
        <dt>Автор</dt><dd>{{ task.createdByName }}</dd>
        <dt>Исполнитель</dt><dd>{{ task.assigneeName ?? '—' }}</dd>
        <dt>Срок</dt><dd>{{ task.dueDate ?? '—' }}</dd>
      </dl>
      <h2>Описание</h2>
      <p class="user-text">{{ task.description }}</p>
      <template v-if="task.result">
        <h2>Результат</h2>
        <p class="user-text">{{ task.result }}</p>
      </template>
      <TaskActions :key="task.id" :task="task" @updated="updateTask" />
    </article>
  </main>
</template>

<style scoped>
article { margin-top: 16px; }
dl { display: grid; grid-template-columns: max-content 1fr; gap: 6px 16px; }
dt { font-weight: 600; }
dd { margin: 0; }
.user-text { white-space: pre-wrap; overflow-wrap: anywhere; }
</style>

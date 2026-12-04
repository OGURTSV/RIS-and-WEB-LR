<script setup>
import { computed, onMounted, ref } from 'vue'
import { assignTask, changeTaskStatus, getAssignees } from '../api/tasks.js'
import { errorMessage } from '../api/client.js'
import { currentUser } from '../services/auth.js'

const props = defineProps({
  task: { type: Object, required: true },
})
const emit = defineEmits(['updated'])

const isCoordinator = computed(() => currentUser.value?.role === 'Coordinator')
const isAssigned = computed(() =>
  currentUser.value?.role === 'SysAdmin' && props.task.assigneeUserId === currentUser.value.id,
)
const canAssign = computed(() => isCoordinator.value && props.task.status === 'New')
const canStart = computed(() => isAssigned.value && props.task.status === 'New')
const canClose = computed(() => isAssigned.value && props.task.status === 'InProgress')
const canCancel = computed(() => {
  const { status, createdByUserId, assigneeUserId } = props.task
  const user = currentUser.value
  if (isCoordinator.value) return status === 'New' || status === 'InProgress'
  if (isAssigned.value) return status === 'InProgress'
  return user?.role === 'Analyst' && user.id === createdByUserId && status === 'New' && assigneeUserId == null
})

const assignees = ref([])
const assigneeUserId = ref(props.task.assigneeUserId)
const dueDate = ref(props.task.dueDate ?? '')
const result = ref('')
const pending = ref(false)
const loadingAssignees = ref(false)
const assigneesError = ref('')
const errorText = ref('')
const feedback = ref('')

async function loadAssignees() {
  loadingAssignees.value = true
  assigneesError.value = ''
  try {
    assignees.value = await getAssignees()
  } catch (error) {
    assigneesError.value = errorMessage(error)
  } finally {
    loadingAssignees.value = false
  }
}

onMounted(() => {
  if (canAssign.value) void loadAssignees()
})

async function update(request, successMessage) {
  if (pending.value) return
  pending.value = true
  errorText.value = ''
  feedback.value = ''
  try {
    const updated = await request()
    emit('updated', updated)
    feedback.value = successMessage
  } catch (error) {
    errorText.value = errorMessage(error)
  } finally {
    pending.value = false
  }
}

function assign() {
  if (!canAssign.value || !assignees.value.some((user) => user.id === assigneeUserId.value)) return
  return update(
    () => assignTask(props.task.id, { assigneeUserId: assigneeUserId.value, dueDate: dueDate.value }),
    'Исполнитель и срок сохранены.',
  )
}

function setStatus(status) {
  return update(
    () => changeTaskStatus(props.task.id, status === 'Closed' ? { status, result: result.value.trim() } : { status }),
    'Статус задачи обновлён.',
  )
}
</script>

<template>
  <section v-if="canAssign || canStart || canClose || canCancel || errorText || feedback" class="task-actions">
    <h2>Действия с задачей</h2>

    <form v-if="canAssign" class="form" @submit.prevent="assign">
      <p v-if="loadingAssignees" role="status">Загружаем исполнителей…</p>
      <p v-else-if="assigneesError" class="error" role="alert">
        {{ assigneesError }} <button type="button" @click="loadAssignees">Повторить</button>
      </p>
      <p v-else-if="!assignees.length">В справочнике пока нет исполнителей.</p>
      <template v-else>
        <label for="task-assignee">Исполнитель</label>
        <select id="task-assignee" v-model.number="assigneeUserId" required :disabled="pending">
          <option :value="null" disabled>Выберите исполнителя</option>
          <option v-for="user in assignees" :key="user.id" :value="user.id">{{ user.fullName }}</option>
        </select>

        <label for="task-due-date">Срок выполнения</label>
        <input id="task-due-date" v-model="dueDate" type="date" required :disabled="pending" />
        <button type="submit" :disabled="pending">Назначить исполнителя</button>
      </template>
    </form>

    <form v-if="canClose" class="form" @submit.prevent="setStatus('Closed')">
      <label for="task-result">Результат выполнения</label>
      <textarea id="task-result" v-model.trim="result" rows="3" maxlength="1000" required :disabled="pending"></textarea>
      <button type="submit" :disabled="pending || !result">Закрыть задачу</button>
    </form>

    <div v-if="canStart || canCancel" class="buttons">
      <button v-if="canStart" type="button" :disabled="pending" @click="setStatus('InProgress')">Взять в работу</button>
      <button v-if="canCancel" class="secondary" type="button" :disabled="pending" @click="setStatus('Cancelled')">Отменить задачу</button>
    </div>

    <p v-if="pending" role="status">Сохраняем…</p>
    <p v-else-if="feedback" role="status">{{ feedback }}</p>
    <p v-if="errorText" class="error" role="alert">{{ errorText }}</p>
  </section>
</template>

<style scoped>
.task-actions { margin-top: 24px; padding-top: 12px; border-top: 1px solid #d9dee5; }
.buttons { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }
.secondary { color: #4f5bd5; background: #fff; }
button:disabled { opacity: 0.6; cursor: wait; }
</style>

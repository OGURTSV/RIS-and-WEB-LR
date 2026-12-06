<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'

import { riskLabels, riskFactorLabels } from '../labels.js'
import { createTask, getServiceAccounts } from '../api/tasks.js'
import { ApiError, errorMessage } from '../api/client.js'

const router = useRouter()

// Три поля из ЛР2; id, number и status выдаёт сервер в ответе
const form = ref({ title: '', serviceAccountId: null, description: '' })
// Текст ошибки для каждого поля; пустая строка — ошибки нет
const errors = ref({ title: '', serviceAccountId: '', description: '' })
// true, пока ждём ответ на POST: кнопка заблокирована, второй клик ничего не делает
const isSubmitting = ref(false)
// Общее сообщение об отказе сервера или отсутствии связи
const submitError = ref('')
const serviceAccounts = ref([])
const accountsLoading = ref(true)
const accountsError = ref('')

async function loadAccounts() {
  accountsLoading.value = true
  accountsError.value = ''
  try {
    serviceAccounts.value = await getServiceAccounts()
  } catch (error) {
    accountsError.value = errorMessage(error)
  } finally {
    accountsLoading.value = false
  }
}

onMounted(loadAccounts)

const selectedAccount = computed(() =>
  serviceAccounts.value.find((account) => account.id === form.value.serviceAccountId),
)
const incompleteAssessment = computed(() =>
  selectedAccount.value?.riskBreakdown.some((factor) => factor.value === null),
)

const riskNumber = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 4 })

// Проверка полей по правилам из docs/api-contract.md. Возвращает true, если ошибок нет.
function validate(title, serviceAccountId, description) {
  errors.value = { title: '', serviceAccountId: '', description: '' }

  if (title.length < 5 || title.length > 80) {
    errors.value.title = 'Заголовок: от 5 до 80 символов.'
  }
  const accountExists = serviceAccounts.value.some((account) => account.id === serviceAccountId)
  if (!Number.isInteger(serviceAccountId) || serviceAccountId <= 0 || !accountExists) {
    errors.value.serviceAccountId = 'Выберите учётную запись из списка.'
  }
  if (description.length < 10 || description.length > 500) {
    errors.value.description = 'Описание: от 10 до 500 символов.'
  }

  return !errors.value.title && !errors.value.serviceAccountId && !errors.value.description
}

async function onCreate() {
  // Защита от двойного клика: пока первый запрос не завершился, второй не отправляем
  if (isSubmitting.value || accountsLoading.value || !serviceAccounts.value.length) return

  const title = form.value.title.trim()
  const description = form.value.description.trim()
  const serviceAccountId = form.value.serviceAccountId

  // Ранний выход: при ошибке в полях запрос не отправляется, форма остаётся заполненной
  if (!validate(title, serviceAccountId, description)) return

  isSubmitting.value = true
  submitError.value = ''
  try {
    await createTask({ title, serviceAccountId, description })
    // Успех: очищаем форму и переходим к списку — он заново загрузится
    // и покажет задачу с номером, который выдал сервер
    form.value = { title: '', serviceAccountId: null, description: '' }
    router.push('/')
  } catch (error) {
    console.error(error)
    submitError.value = errorMessage(error)
    // При 400 сервер говорит, какое поле не так, — показываем у поля
    if (error instanceof ApiError && error.status === 400) {
      for (const field of Object.keys(errors.value)) {
        errors.value[field] = error.fieldErrors?.[field]?.[0] ?? ''
      }
    }
    // Поля формы не очищаем: пользователь исправит и отправит снова
  } finally {
    // Снимаем блокировку при любом исходе, иначе после ошибки кнопка «зависнет»
    isSubmitting.value = false
  }
}

// v-focus: ставит курсор в первое поле, когда страница открывается
const vFocus = { mounted: (el) => el.focus() }
</script>

<template>
  <main aria-labelledby="new-heading">
    <h1 id="new-heading">Новая задача</h1>
    <!-- novalidate: проверки делает наш код и показывает ошибки у полей,
         а не всплывающие подсказки браузера -->
    <form class="form" novalidate @submit.prevent="onCreate">
      <label for="title">Заголовок</label>
      <input
        id="title"
        v-model="form.title"
        v-focus
        type="text"
        maxlength="80"
        placeholder="Например: Бессрочный пароль у svc_backup"
        :aria-invalid="Boolean(errors.title)"
        aria-describedby="title-error"
        @input="errors.title = ''"
      />
      <p v-if="errors.title" id="title-error" class="error">{{ errors.title }}</p>

      <label for="serviceAccountId">Сервисная учётная запись</label>
      <select
        id="serviceAccountId"
        v-model.number="form.serviceAccountId"
        :disabled="accountsLoading || Boolean(accountsError)"
        :aria-invalid="Boolean(errors.serviceAccountId)"
        aria-describedby="account-error"
        @change="errors.serviceAccountId = ''"
      >
        <option :value="null" disabled>Выберите учётную запись</option>
        <option v-for="account in serviceAccounts" :key="account.id" :value="account.id">
          {{ account.samAccountName }} — {{ riskLabels[account.riskLevel] }}{{ account.riskBreakdown.some((factor) => factor.value === null) ? ' (неполная оценка)' : '' }}
        </option>
      </select>
      <p v-if="accountsLoading" class="hint" role="status">Загружаем учётные записи…</p>
      <p v-else-if="accountsError" class="error" role="alert">
        {{ accountsError }} <button type="button" @click="loadAccounts">Повторить</button>
      </p>
      <p v-else-if="!serviceAccounts.length" class="hint">Справочник пока пуст.</p>
      <p v-else-if="errors.serviceAccountId" id="account-error" class="error">
        {{ errors.serviceAccountId }}
      </p>
      <section v-else-if="selectedAccount" class="risk-assessment" aria-label="Оценка риска">
        <p class="hint">
          {{ incompleteAssessment ? 'Минимальный балл' : 'Балл риска' }}
          <strong>{{ riskNumber.format(selectedAccount.riskScore) }} из 1</strong>
          · {{ riskLabels[selectedAccount.riskLevel] }}
        </p>
        <p v-if="incompleteAssessment" class="hint">
          Данных по некоторым факторам нет. Итоговый балл может быть выше.
        </p>
        <details>
          <summary>Расчёт по факторам</summary>
          <div class="risk-table">
            <table aria-label="Вклады факторов риска">
              <thead>
                <tr>
                  <th scope="col">Фактор</th>
                  <th scope="col">Значение</th>
                  <th scope="col">Вес</th>
                  <th scope="col">Вклад</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="factor in selectedAccount.riskBreakdown" :key="factor.code">
                  <th scope="row">{{ riskFactorLabels[factor.code] ?? factor.code }}</th>
                  <td>{{ factor.value === null ? 'Нет данных' : riskNumber.format(factor.value) }}</td>
                  <td>{{ riskNumber.format(factor.weight) }}</td>
                  <td>{{ riskNumber.format(factor.contribution) }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </details>
      </section>

      <label for="description">Описание риска и мероприятий</label>
      <textarea
        id="description"
        v-model="form.description"
        maxlength="500"
        rows="5"
        :aria-invalid="Boolean(errors.description)"
        aria-describedby="description-error"
        @input="errors.description = ''"
      ></textarea>
      <p v-if="errors.description" id="description-error" class="error">
        {{ errors.description }}
      </p>

      <button type="submit" :disabled="isSubmitting || accountsLoading || !serviceAccounts.length">
        {{ isSubmitting ? 'Создаём…' : 'Создать' }}
      </button>
      <p v-if="submitError" class="error" role="alert">{{ submitError }}</p>
    </form>
  </main>
</template>

<style scoped>
.error {
  margin: 4px 0 0;
  font-size: 0.9em;
  color: #b91c1c;
}

[aria-invalid='true'] {
  border-color: #b91c1c;
}

.risk-assessment {
  border-left: 3px solid #cbd5e1;
  padding-left: 12px;
}

.risk-assessment summary {
  cursor: pointer;
}

.risk-table {
  overflow-x: auto;
}

.risk-table table {
  font-size: 0.875rem;
  text-align: left;
  border-collapse: collapse;
  margin-top: 8px;
}

.risk-table th,
.risk-table td {
  padding: 4px 8px;
  border-bottom: 1px solid #e2e8f0;
}

button:disabled {
  cursor: wait;
  opacity: 0.6;
}
</style>

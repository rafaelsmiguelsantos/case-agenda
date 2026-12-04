<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import Password from 'primevue/password'
import SceneBackground from '@/components/ui/SceneBackground.vue'
import TiltCard from '@/components/ui/TiltCard.vue'
import { useAuthStore } from '@/stores/auth'
import { useBusinessRules } from '@/composables/useBusinessRules'

/** Sign in and sign up on one card that flips between the two modes. */
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()
const { hintFor } = useBusinessRules()

const mode = ref<'login' | 'register'>('login')

const form = reactive({
  displayName: '',
  email: 'demo@agenda.dev',
  password: 'agenda123',
})

const isRegister = computed(() => mode.value === 'register')
const ruleHint = computed(() => hintFor(auth.failure))

const canSubmit = computed(() => {
  if (!form.email.trim() || form.password.length < 1) return false
  return !isRegister.value || form.displayName.trim().length >= 2
})

async function submit(): Promise<void> {
  const ok = isRegister.value
    ? await auth.register({
        displayName: form.displayName.trim(),
        email: form.email.trim(),
        password: form.password,
      })
    : await auth.login({ email: form.email.trim(), password: form.password })

  if (ok) {
    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    await router.replace(redirect)
  }
}

function switchMode(): void {
  mode.value = isRegister.value ? 'login' : 'register'
  auth.failure = null
}
</script>

<template>
  <div class="login stage">
    <SceneBackground />

    <div class="login__content">
      <section class="login__pitch">
        <p class="login__eyebrow">.NET 10 · Vue 3 · PrimeVue</p>
        <h1>A contact book with its rules in the open.</h1>
        <p class="login__lead">
          Clean and hexagonal architecture on the backend, CQRS for every use case, and an
          interface that tells you which business rule refused a change.
        </p>

        <ul class="login__facts">
          <li><i class="pi pi-shield" aria-hidden="true" /> JWT protected, one agenda per owner</li>
          <li><i class="pi pi-database" aria-hidden="true" /> EF Core for writes, Dapper for reads</li>
          <li><i class="pi pi-sitemap" aria-hidden="true" /> Ports and adapters, framework free core</li>
        </ul>
      </section>

      <TiltCard class="login__card" :max-angle="5" :lift="18" featured padding="lg" as="section">
        <h2>{{ isRegister ? 'Create an account' : 'Welcome back' }}</h2>
        <p class="login__hint">
          {{
            isRegister
              ? 'At least 8 characters, with one letter and one digit.'
              : 'The seeded demo account is filled in for you.'
          }}
        </p>

        <Message v-if="auth.failure" severity="warn" :closable="false" class="login__error">
          {{ auth.failure.message }}
          <span v-if="ruleHint" class="login__error-hint">{{ ruleHint }}</span>
        </Message>

        <form class="login__form" novalidate @submit.prevent="submit">
          <div v-if="isRegister" class="field">
            <label for="login-name">Display name</label>
            <InputText
              id="login-name"
              v-model="form.displayName"
              autocomplete="name"
              placeholder="Your name"
              fluid
            />
          </div>

          <div class="field">
            <label for="login-email">E-mail</label>
            <InputText
              id="login-email"
              v-model="form.email"
              type="email"
              autocomplete="email"
              fluid
            />
          </div>

          <div class="field">
            <label for="login-password">Password</label>
            <Password
              id="login-password"
              v-model="form.password"
              :feedback="isRegister"
              toggle-mask
              :input-props="{ autocomplete: isRegister ? 'new-password' : 'current-password' }"
              fluid
            />
          </div>

          <Button
            :label="isRegister ? 'Create account' : 'Sign in'"
            :icon="isRegister ? 'pi pi-user-plus' : 'pi pi-sign-in'"
            type="submit"
            :loading="auth.busy"
            :disabled="!canSubmit"
            fluid
          />
        </form>

        <p class="login__switch">
          {{ isRegister ? 'Already have an account?' : 'No account yet?' }}
          <button type="button" @click="switchMode">
            {{ isRegister ? 'Sign in' : 'Create one' }}
          </button>
        </p>
      </TiltCard>
    </div>
  </div>
</template>

<style scoped>
.login {
  position: relative;
  display: grid;
  place-items: center;
  min-height: 100vh;
  padding: 2rem 1.5rem;
}

.login__content {
  position: relative;
  z-index: 1;
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 24rem);
  align-items: center;
  gap: 3.5rem;
  width: 100%;
  max-width: 64rem;
}

.login__eyebrow {
  color: var(--brand-300);
  font-size: 0.74rem;
  font-weight: 700;
  letter-spacing: 0.18em;
  text-transform: uppercase;
}

.login__pitch h1 {
  margin: 0.75rem 0 1rem;
  max-width: 22ch;
}

.login__lead {
  color: var(--text-muted);
  max-width: 46ch;
}

.login__facts {
  display: grid;
  gap: 0.6rem;
  margin: 2rem 0 0;
  padding: 0;
  list-style: none;
  color: var(--text-base);
  font-size: 0.88rem;
}

.login__facts li {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.login__facts i {
  color: var(--accent-400);
}

.login__card h2 {
  font-size: 1.4rem;
}

.login__hint {
  margin-top: 0.35rem;
  color: var(--text-muted);
  font-size: 0.85rem;
}

.login__error {
  margin: 1.1rem 0 0;
}

.login__error-hint {
  display: block;
  margin-top: 0.25rem;
  color: var(--text-muted);
  font-size: 0.8rem;
}

.login__form {
  display: grid;
  gap: 0.9rem;
  margin-top: 1.4rem;
}

.field {
  display: grid;
  gap: 0.35rem;
}

.field label {
  color: var(--text-muted);
  font-size: 0.76rem;
  font-weight: 650;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.login__switch {
  margin-top: 1.25rem;
  color: var(--text-muted);
  font-size: 0.84rem;
  text-align: center;
}

.login__switch button {
  border: 0;
  background: none;
  color: var(--brand-300);
  font: inherit;
  font-weight: 650;
  cursor: pointer;
}

.login__switch button:hover {
  color: var(--brand-200);
}

@media (max-width: 56rem) {
  .login__content {
    grid-template-columns: minmax(0, 1fr);
    gap: 2.25rem;
    max-width: 26rem;
  }

  .login__pitch {
    text-align: center;
  }

  .login__pitch h1,
  .login__lead {
    margin-inline: auto;
  }

  .login__facts {
    justify-items: center;
  }
}
</style>

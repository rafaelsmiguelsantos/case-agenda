<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Menu from 'primevue/menu'
import { useAuthStore } from '@/stores/auth'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const menu = ref<InstanceType<typeof Menu> | null>(null)

const links = [
  { label: 'Dashboard', icon: 'pi pi-chart-bar', to: '/' },
  { label: 'Contacts', icon: 'pi pi-users', to: '/contacts' },
  { label: 'Recycle bin', icon: 'pi pi-trash', to: '/bin' },
]

const accountItems = computed(() => [
  { label: auth.session?.email ?? '', disabled: true },
  { separator: true },
  {
    label: 'Sign out',
    icon: 'pi pi-sign-out',
    command: () => {
      auth.signOut()
      void router.push('/login')
    },
  },
])

const isActive = (to: string) =>
  to === '/' ? route.path === '/' : route.path.startsWith(to)
</script>

<template>
  <header class="topbar">
    <div class="topbar__inner glass">
      <RouterLink to="/" class="topbar__brand">
        <span class="topbar__mark" aria-hidden="true">
          <i class="pi pi-address-book" />
        </span>
        <span class="topbar__wordmark">
          Agenda
          <small>contact book</small>
        </span>
      </RouterLink>

      <nav class="topbar__nav" aria-label="Main">
        <RouterLink
          v-for="link in links"
          :key="link.to"
          :to="link.to"
          class="topbar__link"
          :class="{ 'is-active': isActive(link.to) }"
        >
          <i :class="link.icon" aria-hidden="true" />
          <span>{{ link.label }}</span>
        </RouterLink>
      </nav>

      <div class="topbar__account">
        <Button
          class="topbar__avatar"
          severity="secondary"
          text
          rounded
          :aria-label="`Account menu for ${auth.displayName}`"
          @click="menu?.toggle($event)"
        >
          <span class="topbar__initials">{{ auth.initials || '··' }}</span>
        </Button>
        <Menu ref="menu" :model="accountItems" popup />
      </div>
    </div>
  </header>
</template>

<style scoped>
.topbar {
  position: sticky;
  top: 0;
  z-index: 20;
  padding: 1rem 1.5rem 0;
}

.topbar__inner {
  display: flex;
  align-items: center;
  gap: 1.25rem;
  max-width: 78rem;
  margin: 0 auto;
  padding: 0.6rem 0.9rem;
  border-radius: var(--radius-pill);
  box-shadow: var(--depth-3);
}

.topbar__brand {
  display: flex;
  align-items: center;
  gap: 0.7rem;
  color: var(--text-strong);
}

.topbar__mark {
  display: grid;
  place-items: center;
  width: 2.4rem;
  height: 2.4rem;
  border-radius: 32%;
  background: linear-gradient(140deg, var(--brand-400), var(--brand-700));
  color: #fff;
  font-size: 1.05rem;
  /* The only element that breaks the bar's plane: it reads as the app's badge. */
  transform: perspective(500px) rotateY(-14deg) translateZ(10px);
  box-shadow: var(--glow-brand);
}

.topbar__wordmark {
  display: grid;
  font-weight: 700;
  letter-spacing: -0.01em;
  line-height: 1.1;
}

.topbar__wordmark small {
  color: var(--text-faint);
  font-size: 0.66rem;
  font-weight: 500;
  letter-spacing: 0.12em;
  text-transform: uppercase;
}

.topbar__nav {
  display: flex;
  align-items: center;
  gap: 0.25rem;
  margin-left: auto;
}

.topbar__link {
  display: flex;
  align-items: center;
  gap: 0.45rem;
  padding: 0.45rem 0.85rem;
  border-radius: var(--radius-pill);
  color: var(--text-muted);
  font-size: 0.88rem;
  font-weight: 600;
  transition:
    color var(--t-fast) var(--ease-out-soft),
    background var(--t-fast) var(--ease-out-soft);
}

.topbar__link:hover {
  color: var(--text-strong);
  background: var(--surface-glass-soft);
}

.topbar__link.is-active {
  color: var(--text-strong);
  background: rgba(99, 102, 241, 0.2);
  box-shadow: inset 0 0 0 1px rgba(165, 180, 252, 0.3);
}

.topbar__link i {
  font-size: 0.8rem;
}

.topbar__initials {
  display: grid;
  place-items: center;
  width: 2.1rem;
  height: 2.1rem;
  border-radius: 50%;
  background: linear-gradient(140deg, var(--accent-400), var(--brand-600));
  color: #07101c;
  font-size: 0.75rem;
  font-weight: 750;
}

@media (max-width: 48rem) {
  .topbar__link span {
    display: none;
  }

  .topbar__wordmark small {
    display: none;
  }
}
</style>

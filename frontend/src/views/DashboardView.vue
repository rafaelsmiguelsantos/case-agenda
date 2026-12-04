<script setup lang="ts">
import { computed, onMounted } from 'vue'
import Button from 'primevue/button'
import Skeleton from 'primevue/skeleton'
import AppShell from '@/components/layout/AppShell.vue'
import SectionHeader from '@/components/ui/SectionHeader.vue'
import StatsPanel from '@/components/dashboard/StatsPanel.vue'
import CategoryBreakdown from '@/components/dashboard/CategoryBreakdown.vue'
import ContactGrid from '@/components/contacts/ContactGrid.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import { useAuthStore } from '@/stores/auth'
import { useContactsStore } from '@/stores/contacts'

const auth = useAuthStore()
const contacts = useContactsStore()

onMounted(async () => {
  await contacts.applyFilters({ onlyFavorites: true, pageSize: 6, deletedOnly: false })
  await contacts.loadStats()
})

const firstName = computed(() => auth.displayName.split(' ')[0] ?? '')
</script>

<template>
  <AppShell>
    <SectionHeader
      eyebrow="Overview"
      :title="firstName ? `Good to see you, ${firstName}.` : 'Your agenda at a glance'"
      subtitle="Figures come from a single Dapper round trip over the read model."
    >
      <template #actions>
        <Button
          label="Refresh"
          icon="pi pi-refresh"
          severity="secondary"
          outlined
          :loading="contacts.loading"
          @click="contacts.refresh()"
        />
        <Button label="All contacts" icon="pi pi-arrow-right" icon-pos="right" as="router-link" to="/contacts" />
      </template>
    </SectionHeader>

    <div v-if="!contacts.stats" class="dashboard__loading">
      <Skeleton v-for="index in 5" :key="index" height="7rem" border-radius="22px" />
    </div>
    <StatsPanel v-else :stats="contacts.stats" />

    <div class="dashboard__split">
      <section>
        <SectionHeader
          title="Favourites"
          subtitle="The people you star, capped at 25 by BR-09."
        />

        <ContactGrid
          v-if="contacts.items.length > 0"
          :contacts="contacts.items"
          :favorite-quota-reached="contacts.favoriteQuotaReached"
          :busy="contacts.saving"
          @edit="$router.push('/contacts')"
          @remove="$router.push('/contacts')"
          @favorite="(contact, value) => contacts.setFavorite(contact.id, value)"
        />

        <div v-else class="glass">
          <EmptyState
            icon="pi pi-star"
            title="No favourites yet"
            message="Star a contact and it will show up here, ready to reach."
          >
            <Button label="Browse contacts" icon="pi pi-users" as="router-link" to="/contacts" />
          </EmptyState>
        </div>
      </section>

      <aside>
        <CategoryBreakdown :categories="contacts.stats?.byCategory ?? []" />
      </aside>
    </div>
  </AppShell>
</template>

<style scoped>
.dashboard__loading {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 12.5rem), 1fr));
  gap: 1rem;
}

.dashboard__split {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 20rem);
  gap: 1.75rem;
  margin-top: 2.5rem;
  align-items: start;
}

@media (max-width: 62rem) {
  .dashboard__split {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>

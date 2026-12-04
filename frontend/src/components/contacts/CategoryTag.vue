<script setup lang="ts">
import { computed } from 'vue'
import type { ContactCategory } from '@/types/contact'

const props = defineProps<{ category: ContactCategory }>()

const ICONS: Record<ContactCategory, string> = {
  Personal: 'pi pi-user',
  Work: 'pi pi-briefcase',
  Family: 'pi pi-home',
  Supplier: 'pi pi-truck',
  Other: 'pi pi-tag',
}

const icon = computed(() => ICONS[props.category] ?? ICONS.Other)
</script>

<template>
  <span class="category-tag" :class="`category-tag--${category.toLowerCase()}`">
    <i :class="icon" aria-hidden="true" />
    {{ category }}
  </span>
</template>

<style scoped>
.category-tag {
  --hue: var(--category-other);
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.2rem 0.6rem;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--hue) 14%, transparent);
  border: 1px solid color-mix(in srgb, var(--hue) 34%, transparent);
  color: var(--hue);
  font-size: 0.72rem;
  font-weight: 650;
  letter-spacing: 0.03em;
  white-space: nowrap;
}

.category-tag i {
  font-size: 0.66rem;
}

.category-tag--personal {
  --hue: var(--category-personal);
}
.category-tag--work {
  --hue: var(--category-work);
}
.category-tag--family {
  --hue: var(--category-family);
}
.category-tag--supplier {
  --hue: var(--category-supplier);
}
.category-tag--other {
  --hue: var(--category-other);
}
</style>

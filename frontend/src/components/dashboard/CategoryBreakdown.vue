<script setup lang="ts">
import { computed } from 'vue'
import TiltCard from '@/components/ui/TiltCard.vue'
import CategoryTag from '@/components/contacts/CategoryTag.vue'
import type { CategoryCount } from '@/types/contact'

/**
 * Distribution by category, drawn as bars standing on the stage floor. The bar
 * is a plain div on a z-plane, which keeps it readable and dependency free.
 */
const props = defineProps<{ categories: CategoryCount[] }>()

const total = computed(() =>
  props.categories.reduce((sum, category) => sum + category.count, 0),
)

function share(count: number): number {
  return total.value === 0 ? 0 : count / total.value
}
</script>

<template>
  <TiltCard :max-angle="4" :lift="8" padding="lg">
    <h3 class="breakdown__title">By category</h3>

    <p v-if="categories.length === 0" class="breakdown__empty">
      Nothing to break down yet.
    </p>

    <ul v-else class="breakdown">
      <li v-for="category in categories" :key="category.category" class="breakdown__row">
        <CategoryTag :category="category.categoryName" />
        <div class="breakdown__bar" :class="`tone-${category.categoryName.toLowerCase()}`">
          <span :style="{ width: `${(share(category.count) * 100).toFixed(1)}%` }" />
        </div>
        <span class="breakdown__count mono">{{ category.count }}</span>
      </li>
    </ul>
  </TiltCard>
</template>

<style scoped>
.breakdown__title {
  margin-bottom: 1rem;
}

.breakdown__empty {
  color: var(--text-faint);
  font-size: 0.86rem;
}

.breakdown {
  display: grid;
  gap: 0.7rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.breakdown__row {
  display: grid;
  grid-template-columns: 7.5rem 1fr 2rem;
  align-items: center;
  gap: 0.75rem;
}

.breakdown__bar {
  --hue: var(--category-other);
  height: 9px;
  border-radius: var(--radius-pill);
  background: rgba(129, 140, 248, 0.12);
  overflow: hidden;
  transform: translateZ(10px);
}

.breakdown__bar > span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: linear-gradient(90deg, var(--hue), color-mix(in srgb, var(--hue) 45%, #fff));
  box-shadow: 0 4px 14px color-mix(in srgb, var(--hue) 35%, transparent);
  transition: width var(--t-slow) var(--ease-out-soft);
}

.tone-personal {
  --hue: var(--category-personal);
}
.tone-work {
  --hue: var(--category-work);
}
.tone-family {
  --hue: var(--category-family);
}
.tone-supplier {
  --hue: var(--category-supplier);
}
.tone-other {
  --hue: var(--category-other);
}

.breakdown__count {
  color: var(--text-strong);
  font-weight: 650;
  text-align: right;
}
</style>

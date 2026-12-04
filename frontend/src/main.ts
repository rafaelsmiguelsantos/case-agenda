import { createApp } from 'vue'
import { createPinia } from 'pinia'
import PrimeVue from 'primevue/config'
import ConfirmationService from 'primevue/confirmationservice'
import ToastService from 'primevue/toastservice'
import Tooltip from 'primevue/tooltip'

import { AgendaPreset } from './assets/theme'
import App from './App.vue'
import { router } from './router'
import { useAuthStore } from './stores/auth'

import 'primeicons/primeicons.css'
import './assets/styles/tokens.css'
import './assets/styles/base.css'
import './assets/styles/primevue-overrides.css'

const app = createApp(App)

app.use(createPinia())

app.use(PrimeVue, {
  ripple: true,
  theme: {
    preset: AgendaPreset,
    options: {
      // The interface is dark by design; the class is set on <html>.
      darkModeSelector: '.app-dark',
      // Our own layer comes last so the glass skin wins without !important.
      cssLayer: {
        name: 'primevue',
        order: 'theme, base, primevue, agenda-primevue',
      },
    },
  },
})

app.use(ToastService)
app.use(ConfirmationService)
app.directive('tooltip', Tooltip)

// The HTTP client has to know where the token comes from before the first
// request leaves, so this runs before the router is mounted.
useAuthStore().attachToHttpClient()

app.use(router)
app.mount('#app')

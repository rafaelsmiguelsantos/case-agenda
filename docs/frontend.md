# The frontend

*English · [Português](pt-BR/frontend.md)*

Vue 3 with the composition API and `<script setup>`, TypeScript throughout,
Pinia for state, vue-router for the four screens, PrimeVue 4.5 for the
component library, and Vite for the build.

The brief asked for "strong use of components" and a PrimeVue interface that is
3D and good looking. Both are taken literally: nothing renders markup it could
delegate, and the depth is real CSS 3D rather than a drop shadow.

---

## Layout

```
src/
  assets/
    styles/tokens.css          the design tokens — colour, depth, timing, perspective
    styles/base.css            element defaults, the .glass and .is-3d primitives
    styles/primevue-overrides.css
    theme.ts                   definePreset(Aura) — PrimeVue's tokens, same palette
  types/                       the hand written mirror of the API contract
  services/                    the only modules that know axios and URLs
  stores/                      Pinia: auth, contacts
  composables/                 useTilt, useFormatting, useBusinessRules
  components/
    ui/                        generic: TiltCard, SceneBackground, StatTile,
                               SectionHeader, EmptyState, LoadingGrid
    contacts/                  ContactAvatar, CategoryTag, FavoriteToggle,
                               ContactCard, ContactGrid, ContactFilters,
                               ContactForm, ContactFormDialog, RecycleBinList
    dashboard/                 StatsPanel, CategoryBreakdown
    layout/                    AppShell, AppTopBar
  views/                       LoginView, DashboardView, ContactsView, RecycleBinView
  router/                      routes + the auth guard
  tests/                       setup (jsdom polyfills) and factories
```

The dependency direction is the same idea as the backend's: views compose
components, components take props and emit events, stores own state and call
services, services own HTTP. A component never imports axios, and a service
never imports a store.

---

## The screens

| Route | View | What it does |
| --- | --- | --- |
| `/login` | `LoginView` | sign in or register on one flipping panel; the demo account is one click away |
| `/` | `DashboardView` | `StatsPanel` tiles and `CategoryBreakdown`, from `GET /api/contacts/stats` |
| `/contacts` | `ContactsView` | search, filter, sort, page; the card grid; the create/edit dialog |
| `/recycle-bin` | `RecycleBinView` | deleted contacts, with their remaining restore window (BR-10) |

`router/index.ts` guards everything but `/login` on the auth store, and the
store validates a stored token against `GET /api/auth/me` before the first
render, so a stale token lands on the login screen rather than on a broken
dashboard.

---

## The 3D design system

It is one stage, three primitives and a tokens file. No WebGL, no canvas, no 3D
library: the whole effect is CSS transforms, so the DOM stays accessible and
the bundle stays small.

**The stage.** `--stage-perspective: 1400px` is declared once in
`tokens.css` and used by every 3D element, so all the surfaces share one
vanishing point. Separate perspectives per card is what makes CSS 3D look like
stickers; one shared value makes it look like a room.

**Tilt.** `useTilt` turns the pointer position inside an element into a
rotation around its centre. The transform is written to a reactive style object
rather than straight to the DOM — the component stays declarative and the
effect is unit testable — and updates are coalesced into one
`requestAnimationFrame`. Pointer coordinates come from the event, so moving the
mouse never forces a layout.

```
rotateY = (x - 0.5) × 2 × maxAngle      // x, y are 0..1 inside the element
rotateX = -(y - 0.5) × 2 × maxAngle
```

**Depth.** Four shadow tokens, `--depth-1` to `--depth-4`, form a ramp rather
than a set of arbitrary shadows; a surface moves **up** the ramp when it lifts,
so the shadow and the lift always agree. Decorative blocks inside a card — the
avatar, the category bars — are pushed out on the Z axis, which is what makes a
tilting card look like layers instead of a picture of layers.

**Where depth stops: controls stay on the plate.** Nothing interactive, and no
wrapper that holds something interactive, sits on its own Z plane, and a stage
is never itself `preserve-3d`. Under a perspective, an element pushed along Z
is painted away from its layout box, and nesting perspectives compounds it; the
browser then hit tests the controls that element carries at the wrong place, so
a press and its release land on different elements and the click is never
delivered. A button on a 3D card simply stops answering the mouse. For the same
reason `useTilt` expresses its lift as a `scale`, not a `translateZ`, and
freezes the plate between `pointerdown` and `pointerup` so a press and its
release always agree. `TiltCard.spec.ts` pins the rule.

**Glass.** `.glass` is one class: a translucent surface tint, a backdrop blur,
a hairline border and a top highlight. `SceneBackground` renders the slow
animated gradient and grid behind it, so there is something for the glass to be
glass over.

**The card flip.** `ContactCard` is a real two-sided card: both faces live in
one 3D space with `backface-visibility: hidden`, and the container rotates
180° on its Y axis to show the notes and audit trail on the back. This is also
why `ContactCard` owns its own tilt instead of wrapping `TiltCard` — the flip
and the tilt have to compose on the same element.

**Reduced motion.** `tokens.css` collapses every duration to `1ms` under
`prefers-reduced-motion: reduce`, and `App.vue`, `ContactGrid` and
`SceneBackground` each drop their animation. The result is a flat, fast,
completely usable interface — the 3D is decoration, never the only way to read
something.

---

## Components worth a word

| Component | Why it exists |
| --- | --- |
| `TiltCard` | the generic 3D surface: a slot, a tilt, a sheen. Used by the stat tiles and the panels |
| `ContactAvatar` | initials on a gradient derived deterministically from the contact id, so the same person always gets the same colour |
| `FavoriteToggle` | owns BR-09: disabled with an explanation when the quota is full, optimistic while the request is in flight |
| `ContactForm` | the single form for create and edit, with the client side mirror of BR-01…BR-08 and a live preview of how the phone will be stored |
| `ContactFormDialog` | the PrimeVue dialog around it, so the form itself knows nothing about being in a dialog |
| `LoadingGrid` | skeleton cards in the grid's own geometry, so nothing jumps when the data arrives |
| `EmptyState` | three different empties — no contacts, no search results, empty bin — one component |

---

## Talking to the API

`services/httpClient.ts` is the only module that configures axios. It attaches
the bearer token, and it converts every failure into one shape:

```ts
interface ApiFailure {
  status: number
  code?: string          // the BR-nn from the problem document
  message: string
  fieldErrors?: Record<string, string[]>
}
```

So no component ever sees a status code. `useBusinessRules` maps a `code` to a
human hint, which is how the UI can *explain* a refusal — "you already have 25
favourites" — instead of only reporting it.

Validation is duplicated between `ContactForm.vue` and the server on purpose:
this copy is for instant feedback, the server's copy is the one that decides.
They are kept in step by sharing `AGENDA_LIMITS` and by rendering the server's
field errors whenever they arrive.

---

## Commands

```powershell
npm run dev --prefix frontend
```

```powershell
npm run typecheck --prefix frontend
```

```powershell
npm test --prefix frontend
```

```powershell
npm run build --prefix frontend
```

`build` runs `vue-tsc` first, so a type error fails the build rather than
shipping.

# O frontend

> Versão em português. O original é [frontend.md](../frontend.md). Nomes de
> arquivos, componentes e tokens continuam em inglês, como o código.

Vue 3 com a composition API e `<script setup>`, TypeScript do começo ao fim,
Pinia para estado, vue-router para as quatro telas, PrimeVue 4.5 como
biblioteca de componentes e Vite para o build.

O enunciado pedia "forte uso de componentes" e uma interface PrimeVue 3D e
bonita. Os dois pedidos foram levados ao pé da letra: nada renderiza marcação
que poderia delegar, e a profundidade é 3D de CSS de verdade, não uma sombra.

---

## Organização

```
src/
  assets/
    styles/tokens.css          os tokens de design — cor, profundidade, tempo, perspectiva
    styles/base.css            padrões de elemento, as primitivas .glass e .is-3d
    styles/primevue-overrides.css
    theme.ts                   definePreset(Aura) — os tokens do PrimeVue, mesma paleta
  types/                       o espelho, escrito à mão, do contrato da API
  services/                    os únicos módulos que conhecem axios e URLs
  stores/                      Pinia: auth, contacts
  composables/                 useTilt, useFormatting, useBusinessRules
  components/
    ui/                        genéricos: TiltCard, SceneBackground, StatTile,
                               SectionHeader, EmptyState, LoadingGrid
    contacts/                  ContactAvatar, CategoryTag, FavoriteToggle,
                               ContactCard, ContactGrid, ContactFilters,
                               ContactForm, ContactFormDialog, RecycleBinList
    dashboard/                 StatsPanel, CategoryBreakdown
    layout/                    AppShell, AppTopBar
  views/                       LoginView, DashboardView, ContactsView, RecycleBinView
  router/                      rotas + a guarda de autenticação
  tests/                       setup (polyfills do jsdom) e factories
```

A direção das dependências é a mesma ideia do backend: as views compõem
componentes, os componentes recebem props e emitem eventos, as stores detêm
estado e chamam serviços, os serviços detêm o HTTP. Um componente nunca importa
axios, e um serviço nunca importa uma store.

---

## As telas

| Rota | View | O que faz |
| --- | --- | --- |
| `/login` | `LoginView` | entrar ou registrar em um painel que vira; a conta de demonstração está a um clique |
| `/` | `DashboardView` | os blocos do `StatsPanel` e o `CategoryBreakdown`, de `GET /api/contacts/stats` |
| `/contacts` | `ContactsView` | buscar, filtrar, ordenar, paginar; a grade de cartões; o diálogo de criar/editar |
| `/recycle-bin` | `RecycleBinView` | contatos excluídos, com a janela de restauração restante (BR-10) |

`router/index.ts` protege tudo menos `/login` com base na store de
autenticação, e a store valida um token guardado contra `GET /api/auth/me` antes
do primeiro render, então um token velho cai na tela de login em vez de em um
painel quebrado.

---

## O sistema de design 3D

É um palco, três primitivas e um arquivo de tokens. Sem WebGL, sem canvas, sem
biblioteca 3D: o efeito todo são transforms de CSS, então o DOM continua
acessível e o bundle continua pequeno.

**O palco.** `--stage-perspective: 1400px` é declarado uma vez em `tokens.css`
e usado por todo elemento 3D, para que todas as superfícies compartilhem um
ponto de fuga. Perspectivas separadas por cartão é o que faz o 3D de CSS parecer
adesivo; um valor compartilhado faz parecer um ambiente.

**Tilt.** `useTilt` transforma a posição do ponteiro dentro de um elemento em
uma rotação em torno do seu centro. O transform é escrito em um objeto de estilo
reativo, e não direto no DOM — o componente continua declarativo e o efeito fica
testável — e as atualizações são agrupadas em um único
`requestAnimationFrame`. As coordenadas do ponteiro vêm do evento, então mover o
mouse nunca força um layout.

```
rotateY = (x - 0,5) × 2 × maxAngle      // x e y vão de 0 a 1 dentro do elemento
rotateX = -(y - 0,5) × 2 × maxAngle
```

**Profundidade.** Quatro tokens de sombra, `--depth-1` a `--depth-4`, formam
uma rampa em vez de um conjunto de sombras arbitrárias; uma superfície sobe a
rampa quando se eleva, então a sombra e a elevação sempre concordam. Blocos
decorativos dentro de um cartão — o avatar, as barras de categoria — são
empurrados no eixo Z, que é o que faz um cartão inclinado parecer camadas em vez
de uma foto de camadas.

**Onde a profundidade para: os controles ficam na placa.** Nada interativo, e
nenhum invólucro que contenha algo interativo, fica no próprio plano Z, e um
palco (`stage`) nunca é ele mesmo `preserve-3d`. Sob uma perspectiva, um
elemento empurrado no eixo Z é pintado longe da sua caixa de layout, e aninhar
perspectivas agrava isso; o navegador então testa o clique dos controles que
esse elemento carrega no lugar errado, de modo que o apertar e o soltar caem em
elementos diferentes e o clique nunca é entregue. Um botão em um cartão 3D
simplesmente para de responder ao mouse. Pelo mesmo motivo o `useTilt` expressa
a elevação como `scale`, não como `translateZ`, e congela a placa entre
`pointerdown` e `pointerup`, para que o apertar e o soltar sempre concordem. O
`TiltCard.spec.ts` fixa a regra.

**Vidro.** `.glass` é uma única classe: um tom translúcido de superfície, um
desfoque de fundo, uma borda fina e um brilho no topo. O `SceneBackground`
renderiza o gradiente animado lento e a grade por trás, para que exista algo
sobre o que o vidro seja vidro.

**A virada do cartão.** O `ContactCard` é um cartão de dois lados de verdade:
as duas faces vivem em um espaço 3D com `backface-visibility: hidden`, e o
contêiner rotaciona 180° no eixo Y para mostrar as observações e a trilha de
auditoria no verso. É também por isso que o `ContactCard` tem o seu próprio tilt
em vez de envolver o `TiltCard` — a virada e o tilt precisam se compor no mesmo
elemento.

**Movimento reduzido.** O `tokens.css` reduz toda duração a `1ms` sob
`prefers-reduced-motion: reduce`, e `App.vue`, `ContactGrid` e
`SceneBackground` cada um abandona sua animação. O resultado é uma interface
plana, rápida e completamente usável — o 3D é decoração, nunca a única forma de
ler algo.

---

## Componentes que merecem uma palavra

| Componente | Por que existe |
| --- | --- |
| `TiltCard` | a superfície 3D genérica: um slot, um tilt, um brilho. Usada pelos blocos de estatística e pelos painéis |
| `ContactAvatar` | iniciais sobre um gradiente derivado deterministicamente do id do contato, para que a mesma pessoa receba sempre a mesma cor |
| `FavoriteToggle` | é o dono da BR-09: desabilitado com explicação quando a cota está cheia, otimista enquanto a requisição está em voo |
| `ContactForm` | o formulário único de criar e editar, com o espelho de BR-01…BR-08 no cliente e uma prévia ao vivo de como o telefone será gravado |
| `ContactFormDialog` | o diálogo do PrimeVue em volta dele, para que o formulário em si não saiba que está em um diálogo |
| `LoadingGrid` | cartões esqueleto na geometria da própria grade, para que nada salte quando os dados chegam |
| `EmptyState` | três vazios diferentes — sem contatos, sem resultados de busca, lixeira vazia — em um componente |

---

## Conversando com a API

`services/httpClient.ts` é o único módulo que configura o axios. Ele anexa o
token do portador e converte toda falha em um único formato:

```ts
interface ApiFailure {
  status: number
  code?: string          // o BR-nn do documento de problema
  message: string
  fieldErrors?: Record<string, string[]>
}
```

Assim, nenhum componente jamais vê um código de status. O `useBusinessRules`
mapeia um `code` para uma dica humana, que é como a interface consegue
*explicar* uma recusa — "você já tem 25 favoritos" — em vez de só reportá-la.

A validação é duplicada entre `ContactForm.vue` e o servidor de propósito: esta
cópia serve para retorno imediato, a do servidor é a que decide. As duas são
mantidas em sintonia compartilhando `AGENDA_LIMITS` e renderizando os erros de
campo do servidor sempre que chegam.

---

## Comandos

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

O `build` roda o `vue-tsc` primeiro, então um erro de tipo quebra o build em vez
de ir para produção.

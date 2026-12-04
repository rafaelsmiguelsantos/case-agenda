# Decisões

> Versão em português. O original é [decisions.md](../decisions.md).

Por que o projeto é como é. Cada item é uma escolha que tinha uma alternativa
real; a alternativa é nomeada, porque uma decisão sem alternativa não é uma
decisão.

---

### 1. Arquitetura limpa **e** hexagonal, não uma ou outra

Elas respondem perguntas diferentes. Os anéis respondem "para que lado uma
dependência pode apontar"; o hexágono responde "o que está na fronteira e o que
está atrás de uma porta". Usar as duas dá um arranjo em que o domínio é
comprovadamente isolado e cada pedaço de I/O é nomeado como adaptador.

*Alternativa:* uma solução convencional em três camadas. Recusada porque as
regras de negócio acabam alcançáveis pelo — e moldadas pelo — EF Core.

### 2. O domínio não tem referência de pacote nenhuma

Não "poucas" — nenhuma. É o jeito mais barato de manter as regras honestas, e é
garantido por `ArchitectureTests`, não por disciplina.

*Custo:* sem data annotations, sem `[Required]`, sem classe base de framework.
Os invariantes são escritos como código em construtores e métodos de fábrica, o
que dá mais digitação e regras melhores.

### 3. CQRS com duas tecnologias de acesso a dados diferentes

EF Core para escritas, Dapper para leituras. Escritas precisam de rastreamento
de mudanças, token de concorrência e unidade de trabalho; leituras precisam
exatamente das colunas que a tela mostra, com a busca e a contagem em uma só ida
ao banco. Usar uma ferramenta para ambos significa comprometer uma das duas.

*Alternativa:* projeções do EF Core para as leituras. Perfeitamente razoável
neste tamanho; o Dapper foi escolhido porque o enunciado pedia bibliotecas
acessórias e porque o SQL de leitura fica claramente visível, o que é mais fácil
de revisar do que uma árvore LINQ.

*Proteção contra a armadilha óbvia:* as linhas do Dapper são projetadas pelos
objetos de valor do domínio antes de deixarem o adaptador, então a máscara do
telefone e as iniciais têm uma implementação, não duas.

### 4. `IClock` em todo lugar, `DateTimeOffset.UtcNow` em lugar nenhum

Três regras dependem do instante atual (BR-07, BR-10 e a idade). Com uma porta
de relógio, elas são testadas em datas fixas e são determinísticas; sem ela, são
testadas esperando.

### 5. A exclusão é lógica e reversível

Uma lista de contatos é um dado pessoal que as pessoas apagam por acidente. Uma
janela de 30 dias com uma lixeira visível é o comportamento que o usuário
espera, e faz a coluna `DeletedAtUtc` servir também de trilha de auditoria.

*Custo:* toda consulta precisa dizer `DeletedAtUtc IS NULL`. No lado do EF isso
é um filtro global de consulta, para que não possa ser esquecido; no lado do
Dapper é parte de cada instrução, e os testes verificam.

### 6. As regras ganham identificadores estáveis que chegam ao cliente

`BR-04` viaja na extensão `code` do documento de problema. A SPA pode então
reagir a uma *regra* — desabilitar a estrela, apontar para um campo, explicar a
cota — em vez de casar padrões em texto inglês. Isso também torna verificável a
tabela regra-para-teste em [regras-de-negocio.md](regras-de-negocio.md).

### 7. Regras entre linhas são verificadas duas vezes

BR-04 e BR-05 são verificadas pelo caso de uso *e* sustentadas por um índice
único filtrado. A verificação na aplicação dá um erro bom; o índice fecha a
corrida em que duas requisições concorrentes passam por ela. O `UnitOfWork`
traduz a violação de unicidade de volta para a mesma `BR-04` que quem chamou
teria recebido, então os dois caminhos são indistinguíveis de fora.

### 8. Os eventos são publicados depois do commit, e uma falha é engolida

Uma indisponibilidade do broker não deve desfazer dados que o usuário já foi
informado que foram salvos. A publicação é registrada em log e a requisição é
bem-sucedida. A mensageria também é opcional (`RabbitMq:Enabled=false` por
padrão), com o `NullEventPublisher` como alternativa, então a pilha inteira roda
sem broker instalado.

*Custo:* entrega no máximo uma vez. A correção honesta é um outbox
transacional, que está fora do escopo aqui e é a primeira coisa que eu
acrescentaria para tráfego real.

### 9. A configuração é resolvida pelo contêiner, nunca lida no registro

Isso começou como correção de bug — treze testes de integração falhavam porque
`AddInfrastructure`, `AddJwtAuthentication` e `AddSpaCors` liam `IConfiguration`
antes de o `WebApplicationFactory` ter acrescentado suas próprias fontes.
Resolver via `IOptions` e via o provider consertou os testes e melhorou a fiação
de produção: a configuração agora vem do que o host de fato montou, variáveis de
ambiente de um contêiner incluídas.

### 10. SQLite

Zero instalação, um banco relacional de verdade com índices únicos de verdade e
transações de verdade, e um arquivo que pode ser apagado para começar de novo. O
enunciado permitia qualquer banco.

*Portabilidade:* só `SqliteConnectionFactory` e a migration sabem. Mudar para
PostgreSQL significa um pacote de provider, uma nova migration e uma linha em
`AddInfrastructure`.

### 11. net10.0

O único SDK moderno instalado na máquina é o 10.0.203, e os targeting packs de
net8/net9 não estão presentes. O enunciado pede ".NET 6 ou superior". Todo
pacote é fixado centralmente em `Directory.Packages.props`, então o conjunto de
dependências inteiro se move em um arquivo.

### 12. AutoMapper 16.3.0, fixado deliberadamente

As versões 13.0.1 e 14.0.0 carregam avisos de severidade alta (recursão
descontrolada, CVE-2026-128082 / CVE-2026-128081 / CVE-2026-32933), que o
`dotnet build` expõe como NU1903. A 16.3.0 é a linha corrigida. Vale registrar,
porque o reflexo natural é fixar uma versão antiga "conhecida como boa", e aqui
as versões antigas são as vulneráveis.

### 13. PrimeVue 4.5.5, não 5.x

O PrimeVue 5 desenha um aviso de "Invalid PrimeUI License" sobre a interface
sem uma licença. O 4.5.5 com `@primevue/themes` 4.5.4 é MIT e completo para o
que este projeto usa. A paleta não é combatida com overrides — o `definePreset`
é usado para que os próprios tokens do PrimeVue carreguem as mesmas cores do
`tokens.css`.

### 14. A validação do cliente duplica a do servidor

De propósito, e documentado como tal em `ContactForm.vue`. A cópia do cliente
existe para retorno imediato; a cópia do servidor é a que decide. As duas são
mantidas em sintonia compartilhando os limites em `AGENDA_LIMITS` e renderizando
os erros de campo do servidor sempre que chegam.

### 15. A interface 3D é CSS, não WebGL

Perspectiva, tilt guiado pelo ponteiro, um cartão que vira no eixo Y, sombras de
profundidade em camadas e superfícies de vidro — tudo isso são transforms de
CSS, que não custam nada de bundle, mantêm o DOM acessível e degradam para uma
interface plana e perfeitamente usável sob `prefers-reduced-motion`. Uma cena
WebGL pareceria impressionante e tornaria uma lista de contatos mais difícil de
usar.

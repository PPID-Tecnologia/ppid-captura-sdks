# Lançamento do SDK MAUI

Pacote: `Ppid.Captura.Maui` no NuGet, publicado pelo workflow `publicar.yml` na tag `maui/vX.Y.Z`
(o prefixo `maui/` deixa espaço para outras plataformas neste repositório). A versão vem do `<Version>` de
`maui/src/Ppid.Captura.Maui/Ppid.Captura.Maui.csproj`. Mudança que quebra a API pública sobe a versão maior
(enquanto for `0.x`, a menor).

## O que precisa existir antes do primeiro lançamento (responsabilidade da PPID)

Nada disso é criado pelo repositório nem pelo Claude; é conta e segredo da empresa.

1. Repositório público `PPID-Tecnologia/ppid-captura-sdks` no GitHub.
2. Conta em nuget.org e, de preferência, reserva do prefixo de ID `Ppid.` (a mesma do `Ppid.Sdk`).
3. Em *Trusted Publishing* do nuget.org, política para o repositório `PPID-Tecnologia/ppid-captura-sdks`,
   workflow `publicar.yml`. Para um pacote que ainda não existe, a política pode ser criada já com o ID reservado;
   se o nuget.org exigir que o pacote exista, faça a primeira publicação manual (abaixo) e então cadastre a política.
4. Segredo do repositório `NUGET_USUARIO`: o nome do perfil do nuget.org dono da política (usado pela action `NuGet/login`).

## Passo a passo

1. Branch limpa a partir de `main`, com o CI verde.
2. Subir o `<Version>` no `Ppid.Captura.Maui.csproj`. Troque à mão o número antigo, se houver, nos exemplos de
   instalação dos READMEs (`git grep -n "<versão antiga>" -- '*.md'`).
3. Commit e PR (`chore: versão 0.2.0`), merge em `main`.
4. Tag no commit da `main`, com o CI verde nesse commit:
   ```
   git tag maui/v0.2.0
   git push origin maui/v0.2.0
   ```
5. O `publicar.yml` confere se a tag aponta para a `main` e bate com o `<Version>` (senão aborta), roda testes, build
   Release e pack, e publica o **mesmo `.nupkg` testado** (artefato) no NuGet. Acompanhe na aba *Actions*.
6. Conferir em nuget.org (leva alguns minutos para indexar) e criar a *Release* no GitHub com as notas.

## Recuperação

Versão publicada no NuGet é imutável: **nunca mova nem reutilize a tag**.

- Falha transitória (rede, credencial, indexação): em *Actions*, **Re-run failed jobs**. O push usa `--skip-duplicate`,
  então repetir é seguro.
- Defeito descoberto depois de publicar: corrige-se com `X.Y.(Z+1)` e nova tag; se a versão com defeito não deve ser
  usada, *Deprecate* no nuget.org (unlist não apaga).

## Publicação manual, da sua máquina

Para a primeira publicação do pacote ou se o Actions não puder rodar. O SDK MAUI compila no contêiner
(veja o README da raiz), a partir de um checkout limpo na tag:

```
docker build -t ppid-captura-maui maui/docker
docker run --rm -v "$PWD":/w -w /w ppid-captura-maui sh -c \
  'dotnet test maui/tests/Ppid.Captura.Maui.Testes -c Release && dotnet pack maui/src/Ppid.Captura.Maui -c Release -o /w/nupkg -p:AndroidSdkDirectory=/opt/android-sdk'
dotnet nuget push nupkg/Ppid.Captura.Maui.0.1.0.nupkg --api-key <CHAVE-DE-API> --source https://api.nuget.org/v3/index.json
```

A chave de API é criada em nuget.org (*API Keys*, escopo *Push*, glob `Ppid.*`). Não a grave em arquivo versionado;
revogue depois, se foi só para este lançamento.

# Lançamento do SDK Expo

Pacote: `@ppid-tecnologia/captura-expo` no npm, publicado pelo workflow `publicar-expo.yml` na tag `expo/vX.Y.Z`. A
versão vem do `version` de `expo/package.json`. Mudança que quebra a API pública sobe a versão maior (enquanto for
`0.x`, a menor). Versão com `-` (por exemplo `0.2.0-rc.1`) sai na dist-tag `next`.

## O que precisa existir antes do primeiro lançamento (responsabilidade da PPID)

1. O escopo `@ppid-tecnologia` no npm (já existe: `@ppid-tecnologia/sdk`).
2. Em *Trusted Publisher* do pacote no npm, política para o repositório `PPID-Tecnologia/ppid-captura-sdks`, workflow
   `publicar-expo.yml`. Se o npm exigir que o pacote exista antes da política, faça a primeira publicação manual
   (abaixo) e então cadastre a política.

## Passo a passo

1. Branch limpa a partir de `main`, com o CI verde.
2. Subir o `version` em `expo/package.json` (`npm version --no-git-tag-version 0.2.0` dentro de `expo/`).
3. Commit e PR (`chore(expo): versão 0.2.0`), merge em `main`.
4. Tag no commit da `main`, com o CI verde nesse commit:
   ```
   git tag expo/v0.2.0
   git push origin expo/v0.2.0
   ```
5. O `publicar-expo.yml` confere a tag, roda lint, tipos, testes, build e `npm pack`, e publica o **mesmo `.tgz`
   testado** com provenance. Acompanhe na aba *Actions*.
6. Conferir em npmjs.com e criar a *Release* no GitHub com as notas.

## Recuperação

Versão publicada no npm é imutável: **nunca mova nem reutilize a tag**. Falha transitória: *Re-run failed jobs* (o
npm recusa republicar a mesma versão, então só reexecute se a publicação não chegou a acontecer). Defeito depois de
publicar: `X.Y.(Z+1)` e nova tag; `npm deprecate` na versão com defeito.

## Publicação manual, da sua máquina

A partir de um checkout limpo na tag, com `npm login` de uma conta com acesso ao escopo:

```
cd expo
npm ci && npm run lint && npm run typecheck && npm test && npm run build
npm publish --access public --provenance=false
```

Fora do Actions o npm não gera provenance (o `publishConfig` liga por padrão), daí o `--provenance=false`.

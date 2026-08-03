# Frontend

Aplikacja frontendowa Minecraft Server List oparta na Angular 22 i PrimeNG 22.

## Uruchomienie lokalne

```bash
npm install
npm start
```

Aplikacja będzie dostępna pod adresem `http://localhost:4200/`.

## Środowiska

- development: API pod adresem `http://localhost:5236/api`
- production: API pod względnym adresem `/api`

Konfiguracje znajdują się w katalogu `src/environments`.

## Weryfikacja

```bash
npm run build
npm test -- --watch=false
```

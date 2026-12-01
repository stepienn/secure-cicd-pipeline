# secure-cicd-pipeline

Bezpieczny pipeline CI/CD z promocją zmian i rollbackiem (GitHub Actions + VPS).
Projekt z przedmiotu **Bezpieczeństwo rozwiązań chmurowych**, temat 5: *Pipeline CI/CD dla aplikacji lub infrastruktury*.

## Cele

1. Wdrożenie na produkcję tylko z gałęzi `main` i po zatwierdzeniu.
2. Minimalne uprawnienia pipeline'u i ochrona sekretów.
3. Promocja jednego, niezmiennego obrazu: staging → production.
4. Automatyczny rollback po nieudanym health checku.

## Aplikacja

Prosty edytor notatek w .NET z bazą SQLite. Służy wyłącznie jako obiekt wdrożeń.

- `GET /health` – sprawdzenie stanu po wdrożeniu (podstawa rollbacku)
- `GET /api/info` – wersja obrazu i nazwa środowiska
- `/api/documents` – zapis notatek
- prawy panel strony wczytuje [`panel.html`](src/Edytor.Api/wwwroot/panel.html), zmieniany w pull requestach na potrzeby demonstracji

## Uruchomienie lokalne

```bash
docker compose up --build
```

Aplikacja: http://localhost:8080

Testy:

```bash
dotnet test
```

## Status

- [x] Aplikacja, testy, Dockerfile
- [ ] CI dla pull requestów
- [ ] Budowanie i publikacja obrazu
- [ ] Wdrożenie na staging i production
- [ ] Rollback
- [ ] Scenariusze nadużyć

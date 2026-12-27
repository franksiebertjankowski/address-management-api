# Address Management API

REST-API zum Verwalten von Adressen mit ASP.NET Core (.NET 10), EF Core und InMemory-Datenbank.

## Starten

Voraussetzung: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

```bash
dotnet test                                                              # alle Tests
dotnet user-jwts create --role admin --project src/AddressManagement.Api # Token erzeugen
dotnet run --project src/AddressManagement.Api                           # API starten
```

Swagger UI: http://localhost:5080/swagger. Dort auf **Authorize** klicken und das Token einfügen.
Der Token-Befehl legt den Signaturschlüssel in den User Secrets ab, also außerhalb des Repositorys.
Die API nach dem ersten Erzeugen eines Tokens neu starten, falls sie schon läuft.

## Endpunkte

| Methode | Pfad | Erfolg | Fehler |
|---|---|---|---|
| POST | `/api/addresses` | 201 mit `Location` | 400 |
| GET | `/api/addresses/{id}` | 200 | 404 |
| GET | `/api/addresses` | 200 | 400 |
| PUT | `/api/addresses/{id}` | 200 | 400, 404, 409, 412 |
| PATCH | `/api/addresses/{id}` | 200 | 400, 404, 409, 412 |
| DELETE | `/api/addresses/{id}` | 204 | 400, 404, 409, 412 |

Ohne gültiges Token antwortet jeder Endpunkt mit 401. DELETE verlangt die Rolle `admin`, sonst 403.

Parameter der Liste: `city`, `postalCode`, `page`, `pageSize` (höchstens 100), `sortBy`
(`lastName`, `firstName`, `city`, `postalCode`, `country`), `sortDirection` (`asc`, `desc`).

## Architektur

```
Api  ──────────────►  Application  ──►  Domain
 │                         ▲              ▲
 └──►  Infrastructure  ────┴──────────────┘
```

| Projekt | Inhalt |
|---|---|
| `Domain` | Entität `Address` mit ihren Regeln, ohne externe Pakete |
| `Application` | `AddressService`, DTOs, Mapping, Schnittstelle `IAddressRepository` |
| `Infrastructure` | `DbContext`, `AddressRepository`, Cache |
| `Api` | Controller, Fehlerbehandlung, Authentifizierung, OpenAPI |

`Application` definiert die Repository-Schnittstelle, `Infrastructure` implementiert sie.
Dadurch kennt die Fachlogik EF Core nicht und lässt sich ohne Datenbank testen.

## Designentscheidungen

- **Vier Projekte statt Ordner:** Der Compiler verhindert falsche Abhängigkeiten zwischen den Schichten.
- **Fehler:** Der Service wirft fachliche Exceptions. `ApiExceptionHandler` übersetzt sie an einer Stelle in
  Problem Details (RFC 7807, inzwischen abgelöst durch RFC 9457).
- **Optimistic Concurrency:** Jede Änderung erzeugt eine neue `RowVersion`, die als `ETag` ausgeliefert wird.
  Schickt der Client sie in `If-Match` zurück und ist sie veraltet, folgt 412. Speichern zwei Requests exakt
  gleichzeitig, erkennt EF Core das und es folgt 409. `If-Match` ist freiwillig, damit PUT wie gefordert auch ohne
  Header funktioniert.
- **`RowVersion` als Guid:** Der InMemory-Provider erzeugt keine SQL-Server-`rowversion`. Deshalb setzt die Entität den Wert.
- **PATCH als JSON Merge Patch (RFC 7396):** Fehlende Felder bleiben unverändert, `null` löscht die E-Mail.
- **Soft Delete:** `DeletedAt` wird gesetzt, ein globaler Query Filter blendet gelöschte Adressen aus.
- **Cache:** Ein Decorator um den Service hält einzelne Adressen 60 Sekunden im Speicher und entfernt sie bei
  jeder Änderung. Listen werden nicht gecacht, weil jede Änderung viele Filterkombinationen betreffen kann.
- **Logging:** Strukturiert über `LoggerMessage`, außerhalb von Development als JSON. Geloggt werden nur Ids, keine
  personenbezogenen Daten.
- **Sicher als Standard:** Eine Fallback-Policy verlangt für jeden Endpunkt ein Token.

## Tests

- **Unit-Tests** prüfen Service, Entität und Cache mit einem handgeschriebenen Fake-Repository.
- **Integrationstests** starten die echte Anwendung mit `WebApplicationFactory`. Auch die JWT-Prüfung läuft echt.

## Grenzen

- Die InMemory-Datenbank ist nach jedem Neustart leer und prüft weder Feldlängen noch Transaktionen.
  Für den Produktivbetrieb käme ein relationaler Provider mit Migrationen dazu.
- `IMemoryCache` gilt pro Instanz. Bei mehreren Instanzen wäre ein verteilter Cache wie Redis nötig.
- Soft Delete ersetzt keine Löschung nach DSGVO. Dafür bräuchte es eine Löschfrist mit endgültigem Entfernen.

## KI-Unterstützung

Diese Lösung ist mit Unterstützung von Claude (Anthropic) entstanden.

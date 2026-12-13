# Бизнес-симулятор — журнал
- Core/Library: LibraryDefs, BusinessLibrary, Advisor, LibraryValidator; ContentDb.Library, ContentPack + "library".
- Content/library.json (38 бизнесов, 7 ступеней, 8 путей, 39 статей), UI.tsv +339 строк, таблицы Unity обновлены скриптом.
- Тесты: Core.Tests/Library (20) — зелёные в .NET 8 с NUnit (весь Core.Tests: 337 зелёных, 1 падает только из-за имени сборки
  в облачном стенде); сервер `dotnet test` — 17 зелёных. EditMode/PlayMode в Unity не запускались (Unity в облаке нет).
- Ruling: тесты Core гонялись вне Unity (тот же код, NUnit 3) — Unity недоступен в облаке — если Unity-специфика сломает
  что-то, это покажет первый `tools/unity.sh test-editmode` у владельца.

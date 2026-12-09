# Tests désactivés

Registre des tests désactivés (règle « Running tests and failing tests ») : chaque test porte un `Skip` qui renvoie ici. Réactiver un test retire sa ligne.

| Test | Erreur | Date | Cause supposée |
| --- | --- | --- | --- |
| `AppBarComponentTests.TextBoxDebounce_RaisesOnlyTheLastValue_AfterThePause` | `Assert.Empty() Failure: Collection was not empty, Collection: ["a"]` (net10.0, suite complète, 3,1 s) ; vert au rejeu ciblé | 2026-12-09 | Le debounce d'`OmniTextBox` attend sur l'horloge système (`Task.Delay(Debounce)`) : sous une suite chargée, plus de 150 ms passent entre deux saisies et la première est levée. Correction attendue : faire passer le debounce par `TimeProvider` (comme `OmniCopyButton`) et piloter le temps dans le test. |

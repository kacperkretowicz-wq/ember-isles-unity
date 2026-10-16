# Dokończenie publikacji poza ograniczonym sandboxem

W tej sesji metadane źródłowego worktree są read-only, GitHub jest niedostępny przez DNS, a `/workspace/koordynacja/` jest poza writable roots. Kod, wyniki i raporty są gotowe lokalnie. Oryginalny worktree zachowuje HEAD `7aed89e` i zmienione pliki. Commit zostaje w osobnym Git `/tmp/codex-tempo-git`; pakiet odzyskania `tempo-ekonomia-final.bundle` w katalogu głównym worktree przechowuje go trwale, bez zmiany oryginalnych refs.

Po przywróceniu dostępu można odczytać commit z pakietu i zastosować go w osobnym worktree opartym na **świeżym** origin. Nie nadpisywać zmienionego worktree ani cudzych commitów. Przykład dla koordynatora (operacje poza sandboxem tej sesji):

```bash
cd /workspace/wt-claude-rdzen
git fetch origin
git fetch ./tempo-ekonomia-final.bundle refs/heads/claude/tempo-ekonomia:refs/remotes/tempo-recovery/claude/tempo-ekonomia
git worktree add -b codex/tempo-publish /workspace/wt-tempo-publish origin/claude/tempo-ekonomia
git -C /workspace/wt-tempo-publish cherry-pick 7aed89e..refs/remotes/tempo-recovery/claude/tempo-ekonomia
# Przy konflikcie rozwiązać go w kopii; zachować nowe zmiany origin. Bez force-push.
git -C /workspace/wt-tempo-publish push origin HEAD:refs/heads/claude/tempo-ekonomia
gh pr create --repo kacperkretowicz-wq/ember-isles-unity --draft --base claude/testy-rdzenia --head claude/tempo-ekonomia --title 'Tempo i ekonomia 1–10: model, symulacja i wariant klientek' --body-file Docs/Evidence/TEMPO/DRAFT_PR.md
```

Warunek otwarcia draft PR: udany zwykły push. Nie scalaj. Numer PR dopisać do `CLAUDE_TEMPO.md`. Raport i sekcje Codex ze `STATUS.md` w tym katalogu należy przenieść do wskazanych oryginałów koordynacji po zachowaniu ich aktualnej kopii; nie zgubić nowszych wpisów innych wykonawców. Potrzebny również nowy przebieg Unity z wymaganym nieblokującym flockiem i sprawną licencją/display :3.

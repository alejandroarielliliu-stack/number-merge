# Number Drop PPO v1 archive

Immutable snapshot created after the original PPO run reached step `10,000,460`.
Nothing in this folder replaces or overwrites the original `results/numberdrop-ppo-v1`
run.

## Versioned models

| Artifact | Source step | SHA-256 |
| --- | ---: | --- |
| `models/PPO-10M.onnx` | 10,000,460 | `704FCAD736F1578EC53660E84888820981CE091E5C81C853943727BE728DE53B` |
| `models/PPO-8M.onnx` | 7,999,926 | `4F9F6DB0E746BF9EF4E5D0DCAD8F932BFF2885B5A22A458F727494D07422E864` |
| `checkpoints/PPO-10M-checkpoint.pt` | 10,000,460 | `9964AB98AD6CE8EDA97F101751F776BB8A406D36DCDE2A08ABE785D401F9D081` |
| `checkpoints/PPO-8M-checkpoint.pt` | 7,999,926 | `07697CABC813F037387668FA8A8EE48BA5C9C5D481C198DA91A839699E237481` |

The same ONNX files are imported for Unity at:

- `Assets/Models/NumberDrop/PPO-10M.onnx`
- `Assets/Models/NumberDrop/PPO-8M.onnx`

## Evaluation

- `evaluation/PPO-10M-200-seeds.json`
- `evaluation/PPO-8M-200-seeds.json`
- `evaluation/evaluation-200-shared-seeds.csv`

The CSV contains 1,200 rows: two model evaluations, three policies per
evaluation, and 200 shared seeds. The random and heuristic rows are intentionally
retained in both evaluations so each JSON remains independently reproducible.

CSV SHA-256:
`A5CEFD81D23D1E14B0A87DD16F78A81CA0740690F6B85EA9BB034E7403C88543`.

## Protected source artifacts

These hashes record the source state at archive creation:

| Source | SHA-256 |
| --- | --- |
| `config/number_drop_ppo.yaml` | `8CE86442D8A2340A58C4660F831B9F35BA63FEF7BC320F8351341FCA4C77DE05` |
| `Assets/Scenes/NumberDropTraining.unity` | `2DA0088DCFE9C484848F3420544D9DA7B2B545910465E28D07AA7655ADD79AC8` |
| `Assets/_NumberDrop/Scenes/Game.unity` | `63A5C44F05182C615EE114743E40F47C87A0CEAD65543B41F12F668D01EBF163` |
| `Logs/numberdrop-evaluation-final.json` | `13153938B3431534081D1340433C6D83C4492E4BF384A34C172397A5B6360540` |
| `Logs/numberdrop-evaluation-7999926.json` | `BA02D6F2F602E2432050A5F601ED163D95C0DF830DA3369F208B09DF41FE5FB0` |

`config/number_drop_ppo.original.yaml` is a preserved copy of the original
trainer configuration. The live YAML, the training scene, and `Game.unity` are
not modified by the showcase or diagnostic pipeline.

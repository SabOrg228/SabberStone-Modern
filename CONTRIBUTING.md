# Contributing to SabberStone-Modern

Use [GitHub Issues](https://github.com/SabOrg228/SabberStone-Modern/issues) to report bugs, suggest card interactions worth checking, or ask questions about the simulator.

## Reporting a card interaction

- Give the card names or IDs, the game mode, and the Hearthstone build if you know it.
- List the actions in order. Describe what you expected and what you observed.
- If an event sequence helps explain the interaction, share a short, redacted excerpt. Leave out account details, full logs, game client files, and extracted datasets.

## Submitting a change

Follow the [build and test instructions](README.md#build-and-test). Include the tests you ran in your pull request. For a card interaction fix, add a focused regression test that uses a legal game action and checks the resulting state.

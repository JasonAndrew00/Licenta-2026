# Survival Game

A survival / crafting game built in Unity, developed as a bachelor's thesis project.

## Unity Version

This project uses **Unity 6000.4.0f1**. This version was chosen because it was the
latest available at the time development began.

> To avoid upgrade prompts or import differences, open the project with this exact
> Unity version.

## Repository Structure

The repository is organised across branches:

### `Scripts` branch

Contains all of the C# scripts used in this project.

### `bareProject` branch (WIP)

Contains the two folders required to build the Unity project from scratch:

- **`Assets/`** — all scripts, prefabs, scenes, materials and other project content.
- **`Packages/`** — the package manifest that tells Unity which packages and
  versions to install (URP, Input System, AI Navigation, etc.).

These two folders are enough for Unity to (re)build a fully functioning project.

## Opening the Project

1. Open **Unity Hub**.
2. Click **Add → Add project from disk**.
3. Select the directory that contains the `Assets` and `Packages` folders.

On first open, Unity imports the assets and automatically generates all the remaining
pieces of a working project (the `Library` cache, solution/`.csproj` files, and so on).
This first import can take a few minutes.

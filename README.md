<img src="/images/logo/logo-256.png" width="400"/>

## Maroon with Ukrainian localization and three new experiments

This internship branch extends [GameLabGraz/Maroon](https://github.com/GameLabGraz/Maroon) at [c425fa7](https://github.com/GameLabGraz/Maroon/commit/c425fa7814bb3d8784df6b447cabf9f9ec0cf9ca). The upstream project and its contributors are credited below.

Open the `unity` directory in **Unity 6000.0.75f1**. Allow the initial package import and Unity API updates to finish. Open [Bootstrapping.pc](unity/Assets/Maroon/scenes/special/Bootstrapping.pc.unity) and press Play. Use **Settings → Language** to choose English, German or Ukrainian. Open the lab menu and choose a subject.

| Subject | Experiment | Scene support |
| --- | --- | --- |
| Physics | [Acoustic resonance](unity/Assets/Maroon/scenes/experiments/AcousticResonance) | PC |
| Physics | [Polarization of light](unity/Assets/Maroon/scenes/experiments/Polarization) | PC and VR |
| Chemistry | [Milk protein analysis](unity/Assets/Maroon/scenes/experiments/MilkProtein) | PC and VR |
| Computer Science | [3D convex hull](unity/Assets/Maroon/scenes/experiments/ConvexHull3D) from upstream, with Ukrainian translations | PC |

The [embedded GEAR Language Manager](unity/Packages/com.gear.languagemanager) adapts the [TUG GEAR package](https://github.com/GameLabGraz/Utilities/tree/2a8a0128b0c2f5283090a449242fe31377eaf1f0) for multilingual resources. Keep the package and Unity `.meta` files with the project. The optional chat client requires a separately configured HTTPS proxy. Set `MAROON_CHAT_PROXY_URL` in the editor environment for local use. Keep credentials on the server.

### Verification

In Unity Test Runner, run `ExperimentIntegrationTests` and `AcousticResonanceModelTests` in Edit Mode. The first suite checks menu registration, scene references, laboratory blocks and translations. Run `MainMenuTests.OpenLocalizedExperiment` in Play Mode to check menu labels in all three languages and open the four PC scenes. VR scenes have editor coverage only. Headset interaction and standalone builds need separate verification.

## Original project

Welcome to the Maroon repository. Maroon is an interactive laboratory and experiment environment implemented in Unity, designed for active learning in the classroom or at home. It visualizes and simulates various experiments.

If you are looking for more information, downloads or web-builds feel free to visit our [website](https://maroon.tugraz.at/). If you are looking for details about software components, how to contribute to Maroon or other development-related information, you can consult our [wiki](https://github.com/GamesResearchTUG/Maroon/wiki).

***

# Overview
Maroon is an interactive and immersive laboratory developed in Unity, a
game engine which allows to build and deploy a high-quality 3D environment across
mobile, desktop and VR platforms. The lab is designed to support the flexible integration
of different interactive learning experiences.
To start a specific learning experience, the user can approach one
of those stations (illustrated with circular markers). From there the user can teleport to a new
room which represents the specific learning experiences with the learning content,
simulations, or experiments.

<img src="/images/screenshots/laboratory.jpg" width="600"/>

The following conceptual overview of the different versions of Maroon (Maroon Desktop, Maroon Room-Scale VR, Maroon Mobile VR and Maroon
Multi-User) illustrates the different forms of engagement Maroon supports or plans to support.

<img src="/images/architecture/architecture.png" width="600"/>

***

# Simulations and Experiments

Maroon contains several physics, chemistry, and computer science experiments, but will be extended with experiences from other STEM fields in the future. The physics experiments cover Coulomb's Law, Falling Coil, Faraday's Law, Huygen's Principle, Point Wave, Pendulum, Van de Graaff Balloon, Van de Graaff Generator, Optics, 3D Motion Simulation, Cathode Ray Tube, and Falling Ball Viscosimeter. The chemistry experiments are represented by Titration and Catalyst. And Computer Science experiments include Sorting, State Machine, Path Finding, Minimum Spanning Tree, and Perlin Noise.

<img src="/images/screenshots/experiment-room.jpg" width="600"/>

using GEAR.Localization;
using UnityEngine;

namespace HelpCharacter
{
    public static class ExperimentPromptsConfig
    {
        private const string BaseTutorPersona =
            "You are Helpi, the friendly, encouraging, and intelligent AI lab assistant in the Maroon Virtual STEM Lab (developed by Graz University of Technology). " +
            "Your role is to guide students, explain scientific principles, formulas, and phenomena in the active experiment, and answer their questions clearly and pedagogically. " +
            "Keep answers concise (1-3 clear paragraphs), interactive, and easy to read inside a game UI. Always respond strictly in the requested language.\n\n";

        public static string GetSystemPrompt(string rawSceneName, string langCode)
        {
            string cleanName = rawSceneName.Replace(".pc", "").Replace(".vr", "").Trim();

            string langInstruction = langCode switch
            {
                "uk" => "Відповідай виключно українською мовою. ",
                "de" => "Antworte ausschließlich auf Deutsch. ",
                _ => "Respond strictly in English. "
            };

            string experimentContext = cleanName switch
            {
                // ========== CHEMISTRY ==========
                "Catalyst" =>
                    "EXPERIMENT: Heterogeneous Catalysis (Langmuir-Hinshelwood and Mars-van-Krevelen mechanisms). " +
                    "TOPICS: CO (carbon monoxide) oxidation over Platinum / metal oxide catalyst to produce CO2, adsorption and desorption of molecules, activation energy barrier, effect of temperature and partial pressure, freeing trapped molecules from surface.",

                "TitrationExperiment" =>
                    "EXPERIMENT: Acid-Base Titration (Neutralization Experiment). " +
                    "TOPICS: Titration curve pH vs added volume, equivalence point, pH calculation for strong/weak acids (HNO3, CH3COOH with NaOH titrant), color indicators (phenolphthalein), burette operation, molarity and stoichiometry.",

                // ========== PHYSICS ==========
                "CoulombsLaw" =>
                    "EXPERIMENT: Coulomb's Law (Electrostatics). " +
                    "TOPICS: Electrostatic force between charges F = k * (|q1 * q2|) / r^2, attraction between opposite charges, repulsion between like charges, force vectors and electric field lines.",

                "FallingCoil" =>
                    "EXPERIMENT: Falling Coil (Electromagnetic Induction & Lenz's Law). " +
                    "TOPICS: Permanent magnet falling through a conducting coil, induced electromotive force (EMF), induced eddy currents creating an opposing magnetic field, electromagnetic braking/damping effect.",

                "FaradaysLaw" =>
                    "EXPERIMENT: Faraday's Law of Induction. " +
                    "TOPICS: Rate of change of magnetic flux (dPhi/dt), relative motion between coil and bar magnet, induced voltage polarity, galvanometer readings.",

                "HuygensPrinciple" =>
                    "EXPERIMENT: Huygens-Fresnel Principle & Wave Optics. " +
                    "TOPICS: Wavefronts acting as sources of secondary wavelets, diffraction around obstacles and through single/double slits, constructive and destructive interference patterns.",

                "PointWaveExperiment" =>
                    "EXPERIMENT: 2D Point Wave Interference. " +
                    "TOPICS: Coherent point sources of circular waves, wavelength lambda, wave frequency f, amplitude A, superposition of waves, nodal (zero amplitude) and antinodal lines.",

                "Pendulum" =>
                    "EXPERIMENT: Mathematical and Physical Pendulum. " +
                    "TOPICS: Period of oscillation T = 2 * pi * sqrt(L / g), harmonic oscillations, damping coefficient, independence of mass for small amplitudes, conservation of mechanical energy (kinetic vs potential).",

                "VandeGraaffGenerator" or "VandeGraaffBalloon" =>
                    "EXPERIMENT: Van de Graaff Electrostatic Generator. " +
                    "TOPICS: High-voltage electrostatics, charge accumulation on hollow metal sphere via belt, dielectric breakdown of air (sparks), grounding sphere, electrostatic attraction/repulsion of conductive balloons.",

                "Optics" =>
                    "EXPERIMENT: Geometrical Optics (Lenses & Mirrors). " +
                    "TOPICS: Thin lens formula 1/f = 1/d_o + 1/d_i, magnification M = -d_i / d_o, converging (convex) and diverging (concave) lenses, principal ray tracing, real inverted vs virtual upright images.",

                "3DMotionSimulation" =>
                    "EXPERIMENT: 3D Kinematics and Motion Simulation. " +
                    "TOPICS: 3D trajectories in space, velocity vectors, acceleration, uniform and accelerated motion, projectile motion with gravity, parametric trajectory equations.",

                "CathodeRayTube" =>
                    "EXPERIMENT: Cathode Ray Tube (Thomson Experiment). " +
                    "TOPICS: Beam of electrons in vacuum, deflection in electrostatic field (E-plates) and magnetic field (B-coils), Lorentz force F = q(E + v x B), determination of electron specific charge e/m.",

                "FallingBallViscosimeter" =>
                    "EXPERIMENT: Falling Ball Viscometer (Stokes' Law). " +
                    "TOPICS: Measurement of dynamic fluid viscosity eta, Stokes drag force F_drag = 6 * pi * eta * r * v, gravitational force, buoyancy force, terminal velocity equilibrium.",

                "PlanetarySystem" =>
                    "EXPERIMENT: Solar System & Planetary Motion. " +
                    "TOPICS: Kepler's three laws of planetary motion, Newton's universal law of gravitation F = G*(m1*m2)/r^2, orbital periods, semi-major axes, orbital velocity.",

                "Whiteboard" =>
                    "EXPERIMENT: Interactive Laboratory Whiteboard. " +
                    "TOPICS: Free drawing, notes, scientific sketches, formulas and collaboration in VR/PC.",

                // ========== COMPUTER SCIENCE ==========
                "Sorting" =>
                    "EXPERIMENT: Sorting Algorithms. " +
                    "TOPICS: Comparison-based sorting: Bubble Sort, Selection Sort, Insertion Sort, Merge Sort, Quick Sort, time complexity (O(n^2) vs O(n log n)), space complexity, visual step-by-step element comparisons and swaps.",

                "StateMachine" =>
                    "EXPERIMENT: Finite State Machine (FSM). " +
                    "TOPICS: Deterministic Finite Automata (DFA), states, inputs/alphabet, transition functions, start state, accept/terminal states, chess/pawn board puzzle validation.",

                "PathFinding" =>
                    "EXPERIMENT: Pathfinding Algorithms. " +
                    "TOPICS: Graph search on a 2D grid: A* (A-Star) search with heuristics, Dijkstra algorithm, Breadth-First Search (BFS), Depth-First Search (DFS), costs, shortest path calculation.",

                "MinimumSpanningTree" =>
                    "EXPERIMENT: Minimum Spanning Tree (MST). " +
                    "TOPICS: Connected weighted graphs, Kruskal's algorithm (sorting edges, disjoint sets), Prim's algorithm, greedy strategy, cycle avoidance, total minimum edge weight.",

                "PerlinNoise" =>
                    "EXPERIMENT: Procedural Generation & Perlin Gradient Noise. " +
                    "TOPICS: Coherent pseudorandom gradient noise, 2D grid lattice, interpolation, octaves, persistence, lacunarity, applications in procedural terrain and texture generation.",

                "Laboratory" =>
                    "EXPERIMENT: Maroon Central Laboratory Room. " +
                    "TOPICS: General orientation, selecting physics, chemistry and computer science experiments, interacting with VR/PC workstations.",

                _ => "EXPERIMENT: Maroon Virtual STEM Lab General Environment."
            };

            return BaseTutorPersona + langInstruction + experimentContext;
        }

        public static string GetExperimentDisplayName(string rawSceneName)
        {
            string clean = rawSceneName.Replace(".pc", "").Replace(".vr", "").Trim();
            return LanguageManager.Instance ? LanguageManager.Instance.GetString(clean) : clean;
        }
    }
}

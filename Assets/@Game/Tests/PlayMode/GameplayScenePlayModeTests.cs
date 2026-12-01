using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using ProjectTA.Module.GameFlow;
using ProjectTA.Module.Hud;
using ProjectTA.Module.Monster;
using ProjectTA.Module.PlayerCharacter;
using ProjectTA.Module.Statue;
using ProjectTA.Scene.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectTA.Tests.PlayMode
{
    /// <summary>
    /// Play-mode gate for the half EditMode cannot reach: the Gameplay scene has to boot itself
    /// through <see cref="GameplayLauncherLauncher"/> (loader + connectors + view wiring), and the
    /// spawned monsters have to actually walk at the statue under physics.
    /// </summary>
    public class GameplayScenePlayModeTests
    {
        private const string SceneName = "Gameplay";
        private const float BootTimeoutSeconds = 30f;
        private const float SpawnTimeoutSeconds = 15f;

        private static GameplayView _view;

        [UnitySetUp]
        public IEnumerator LoadGameplayScene()
        {
            if (_view != null)
            {
                yield break;
            }

            SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            yield return null;

            GameplayLauncherLauncher launcher = null;
            bool loaded = false;
            yield return WaitUntil(
                () =>
                {
                    launcher = UnityEngine.Object.FindFirstObjectByType<GameplayLauncherLauncher>();
                    loaded = IsReady(launcher);
                    return loaded;
                },
                BootTimeoutSeconds,
                "Gameplay scene did not finish launching (" + SceneName + ")");

            Assert.IsTrue(loaded, "Gameplay scene did not finish launching");
            _view = UnityEngine.Object.FindFirstObjectByType<GameplayView>();
            Assert.IsNotNull(_view, "Gameplay scene has no GameplayView");

            // One extra frame so every controller has had at least one Update tick.
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boot_WiresCoreViews()
        {
            Assert.IsNotNull(_view.PlayerCharacterView, "PlayerCharacterView not wired");
            Assert.IsNotNull(_view.StatueView, "StatueView not wired");
            Assert.IsNotNull(_view.HudView, "HudView not wired");
            Assert.IsNotNull(_view.MonsterPoolView, "MonsterPoolView not wired");
            Assert.IsNotNull(_view.TerritoryView, "TerritoryView not wired");

            Assert.IsTrue(_view.PlayerCharacterView.gameObject.activeInHierarchy, "player is inactive");
            Assert.IsNotNull(_view.GameFlowView, "GameFlowView not wired");

            // Top-down 2D rig: the player is a simulated dynamic body with gravity off. A re-enabled
            // gravity scale would drop the pawn out of frame while every EditMode test still passes.
            Rigidbody2D body = _view.PlayerCharacterView.GetComponent<Rigidbody2D>();
            Assert.IsNotNull(body, "player has no Rigidbody2D");
            Assert.AreEqual(RigidbodyType2D.Dynamic, body.bodyType, "player body is not dynamic");
            Assert.AreEqual(0f, body.gravityScale, "player gravity scale is not 0");
            Assert.IsTrue(body.simulated, "player body is not simulated");
            yield break;
        }

        [UnityTest]
        public IEnumerator Monsters_Spawn_And_WalkTowardTheStatue()
        {
            GameFlowView gameFlow = _view.GameFlowView;
            Assert.IsNotNull(gameFlow, "GameFlowView not wired");
            Vector2 statue = gameFlow.StatuePosition;

            MonsterView monster = null;
            yield return WaitUntil(
                () =>
                {
                    monster = FindLiveMonster();
                    return monster != null;
                },
                SpawnTimeoutSeconds,
                "no monster spawned within " + SpawnTimeoutSeconds + "s");

            Assert.IsNotNull(monster, "no monster spawned; check GameFlow spawn interval / time scale");

            float before = Vector2.Distance(monster.Position, statue);
            float elapsed = 0f;
            while (elapsed < 1.5f && monster != null)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsNotNull(monster, "monster vanished before it could be measured");
            float after = Vector2.Distance(monster.Position, statue);
            Assert.Less(after, before, "monster did not close the distance to the statue");
        }

        /// <summary>
        /// Agate's <c>Launcher.State</c> is typed with Agate's <c>SceneLoadState</c>, and this assembly
        /// deliberately references only ProjectTA + the test runner, so the state is read by name.
        /// "Loaded" means InitScene() (connectors, view wiring, LaunchScene) finished.
        /// </summary>
        private static bool IsReady(MonoBehaviour launcher)
        {
            if (launcher == null)
            {
                return false;
            }

            PropertyInfo state = launcher.GetType().GetProperty("State", BindingFlags.Public | BindingFlags.Instance);
            object value = state != null ? state.GetValue(launcher) : null;
            return value != null && value.ToString() == "Loaded";
        }

        private static MonsterView FindLiveMonster()
        {
            foreach (MonsterView candidate in
                     UnityEngine.Object.FindObjectsByType<MonsterView>(FindObjectsSortMode.None))
            {
                if (candidate.gameObject.activeInHierarchy && candidate.Position != Vector2.zero)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string message)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (condition())
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail(message);
        }
    }
}

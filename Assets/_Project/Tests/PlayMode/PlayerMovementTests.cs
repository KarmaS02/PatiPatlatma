using System.Collections;
using NUnit.Framework;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Entities.Players;
using PatiPatlatma.Grid;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PatiPatlatma.Tests.PlayMode
{
    /// <summary>
    /// Test haritası (15x13): kenarlar duvar, (çift x, çift y) iç hücreler kitaplık. Oyuncu (1,11)'de doğar.
    /// Girdi, sanal klavye ile gerçek Input System yolundan verilir.
    /// </summary>
    public class PlayerMovementTests : InputTestFixture
    {
        private static readonly GridPosition Spawn = new(1, 11);
        private Keyboard _keyboard;
        private Player _player;
        private GridManager _grid;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        private IEnumerator LoadLevel()
        {
            yield return SceneManager.LoadSceneAsync("Level_Test", LoadSceneMode.Single);
            yield return null;
            _player = Object.FindAnyObjectByType<Player>();
            _grid = ServiceLocator.Get<GridManager>();
            Assert.IsNotNull(_player, "Player yok.");
        }

        private IEnumerator WaitUntilStopped(float timeout = 2f)
        {
            float t = 0f;
            while (_player.IsMoving && t < timeout)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Player_SpawnsRegisteredInItsCell()
        {
            yield return LoadLevel();

            Assert.AreEqual(Spawn, _player.Position);
            Assert.IsTrue(_grid.Model.GetCell(Spawn).Contains(_player));
            Assert.AreEqual(_grid.CellToWorld(Spawn), _player.transform.position);
        }

        [UnityTest]
        public IEnumerator HoldingRight_WalksCorridor_AndStopsAtWall()
        {
            yield return LoadLevel();

            Press(_keyboard.dKey);
            yield return new WaitForSeconds(3.5f);
            Release(_keyboard.dKey);
            yield return WaitUntilStopped();

            var end = new GridPosition(13, 11);
            Assert.AreEqual(end, _player.Position, "Duvara kadar yürümeli, duvarın içine girmemeli.");
            Assert.AreEqual(_grid.CellToWorld(end), _player.transform.position, "Hücre merkezine oturmalı.");
            Assert.IsFalse(_grid.Model.GetCell(Spawn).Contains(_player));
        }

        [UnityTest]
        public IEnumerator PressingIntoBorder_DoesNotMove_ButTurnsToFace()
        {
            yield return LoadLevel();

            Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.5f);
            Release(_keyboard.wKey);

            Assert.AreEqual(Spawn, _player.Position);
            Assert.AreEqual(Direction.Up, _player.Facing);
        }

        [UnityTest]
        public IEnumerator TapMovesExactlyOneCell()
        {
            yield return LoadLevel();

            Press(_keyboard.sKey);
            yield return null;
            yield return null;
            Release(_keyboard.sKey);
            yield return WaitUntilStopped();

            Assert.AreEqual(Spawn.Step(Direction.Down), _player.Position);
        }

        [UnityTest]
        public IEnumerator BlockedPrimary_SlidesAlongHeldSecondary()
        {
            yield return LoadLevel();
            var start = new GridPosition(2, 11); // altında (2,10) kitaplık var
            _player.Teleport(start);

            Press(_keyboard.dKey);   // önce sağ (ikincil olur)
            yield return null;
            Press(_keyboard.sKey);   // sonra aşağı (birincil, ama kapalı)
            yield return new WaitForSeconds(0.4f);
            Release(_keyboard.sKey);
            Release(_keyboard.dKey);
            yield return WaitUntilStopped();

            Assert.AreNotEqual(start, _player.Position, "Köşede takılmamalı; sağa kaymalı.");
            Assert.IsFalse(_grid.Model.GetCell(new GridPosition(2, 10)).Contains(_player));
        }
    }
}

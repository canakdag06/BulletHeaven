using UnityEngine;
using BulletHeaven.Statues;

namespace BulletHeaven.Core
{
    public class PlayingState : IGameState
    {
        private readonly GameManager _gameManager;
        private readonly EnemySpawner _spawner;

        // Guard: prevents a second ChangeState call if Tick fires again in the same frame
        private bool _hasEnded;

        public PlayingState(GameManager gameManager, EnemySpawner spawner)
        {
            _gameManager = gameManager;
            _spawner = spawner;
        }

        public void Enter()
        {
            _hasEnded = false;
            _gameManager.SetInputEnabled(true);
            _gameManager.ResetRoundStats();
            _spawner?.StartSpawning();
        }

        public void Tick()
        {
            if (_hasEnded) return;

            _gameManager.RoundTimer += Time.deltaTime;

            // FloorToInt: 0.9 → 0, so the display stays on 00:00 until the first second completes.
            int secondsElapsed = Mathf.FloorToInt(_gameManager.RoundTimer);
            _gameManager.EvaluateTimerChange(secondsElapsed);

            if (StatueRegistry.AllActivated())
            {
                _hasEnded = true;
                _gameManager.ChangeState(new GameWonState(_gameManager, _spawner));
            }
        }

        public void Exit()
        {
            _spawner?.StopSpawning();
        }
    }
}

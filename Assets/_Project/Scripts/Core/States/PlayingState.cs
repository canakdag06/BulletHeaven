using UnityEngine;

namespace BulletHeaven.Core
{
    public class PlayingState : IGameState
    {
        private readonly GameManager _gameManager;
        private readonly EnemySpawner _spawner;

        public PlayingState(GameManager gameManager, EnemySpawner spawner)
        {
            _gameManager = gameManager;
            _spawner = spawner;
        }

        public void Enter()
        {
            _gameManager.SetInputEnabled(true);
            _gameManager.ResetRoundStats();
            _spawner?.StartSpawning();
        }

        public void Tick()
        {
            _gameManager.RoundTimer += Time.deltaTime;

            // FloorToInt: 0.9 → 0, so the display stays on 00:00 until the first second completes.
            int secondsElapsed = Mathf.FloorToInt(_gameManager.RoundTimer);
            _gameManager.EvaluateTimerChange(secondsElapsed);
        }

        public void Exit()
        {
            _spawner?.StopSpawning();
        }
    }
}

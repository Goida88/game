using UnityEngine;

using RiftHunter.Player;

using RiftHunter.Rifts;

using RiftHunter.UI;



namespace RiftHunter.Core

{

    public class GameManager : MonoBehaviour

    {

        [SerializeField] private RiftManager riftManager;

        [SerializeField] private int riftsToWin = 8;



        public int ClosedRifts { get; private set; }

        public bool IsGameOver { get; private set; }

        public bool PlayerVictory { get; private set; }



        private void OnEnable()

        {

            RiftController.RiftClosed += HandleRiftClosed;

        }



        private void OnDisable()

        {

            RiftController.RiftClosed -= HandleRiftClosed;

        }



        private void Start()

        {

            if (riftManager != null)

            {

                riftManager.BeginSpawning();

            }

        }



        public void Lose()

        {

            if (IsGameOver)

            {

                return;

            }



            IsGameOver = true;

            GameOverPresenter.Show();

            Time.timeScale = 0f;

            Debug.Log("Game over. The arena was consumed by rifts.");

        }



        private void HandleRiftClosed(RiftController rift)

        {

            ClosedRifts++;

            Debug.Log($"Closed rifts: {ClosedRifts}/{riftsToWin}");



            if (ClosedRifts >= riftsToWin)

            {

                Win();

            }

        }



        private void Win()

        {

            if (IsGameOver)

            {

                return;

            }



            PlayerVictory = true;

            IsGameOver = true;

            VictoryCelebrationPresenter.Show();

            Time.timeScale = 0f;

            Debug.Log("Victory. All unstable rifts are closed.");

        }

    }

}


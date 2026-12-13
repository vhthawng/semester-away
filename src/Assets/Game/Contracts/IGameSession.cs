using System;

namespace HocKyDauTien.Game.Contracts
{
    public interface IGameSession
    {
        SaveSlotData CurrentSlot { get; }
        int PendingSlotIndex { get; }
        SaveSlotData PendingExistingSlot { get; }

        void BeginNewCharacterFlow(int targetSlotIndex, SaveSlotData existingSlot, string returnSceneName, string nextSceneName);
        SaveSlotData CommitNewCharacter(PlayerProfile confirmedProfile);
        void CancelNewCharacterFlow();
        void LoadSlot(SaveSlotData slotData);

        event Action<SaveSlotData> OnSlotCommitted;
        event Action OnNewCharacterCancelled;
    }
}

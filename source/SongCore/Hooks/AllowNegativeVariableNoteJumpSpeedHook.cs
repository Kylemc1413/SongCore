using System;
using System.Reflection;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using UnityEngine;
using Zenject;

namespace SongCore.Hooks
{
    /// <summary>
    /// By default, the provider uses the highest note jump speed value, capping it at <see cref="VariableMovementDataProvider.kMinNoteJumpMovementSpeed"/>.
    /// This allows it to also use the lowest NJS value when the initial one is negative, capping it at -<see cref="VariableMovementDataProvider.kMinNoteJumpMovementSpeed"/>.
    /// </summary>
    internal class AllowNegativeVariableNoteJumpSpeedHook : IInitializable, IDisposable
    {
        private readonly VariableMovementDataProvider _variableMovementDataProvider;

        private ILHook _variableMovementDataProviderHook = null!;

        private AllowNegativeVariableNoteJumpSpeedHook(VariableMovementDataProvider variableMovementDataProvider)
        {
            _variableMovementDataProvider = variableMovementDataProvider;
        }

        public void Initialize()
        {
            _variableMovementDataProviderHook = new ILHook(typeof(VariableMovementDataProvider).GetMethod(nameof(VariableMovementDataProvider.ManualUpdate), BindingFlags.Instance | BindingFlags.NonPublic)!, ctx =>
            {
                var cursor = new ILCursor(ctx);
                cursor.RemoveRange(10);
                cursor.EmitLdarg0();
                cursor.EmitLdarg1();
                cursor.EmitDelegate(GetNoteJumpMovementSpeed);
            }, true);
        }

        public void Dispose()
        {
            _variableMovementDataProviderHook.Dispose();
        }

        private float GetNoteJumpMovementSpeed(float songTime)
        {
            var noteJumpSpeed = _variableMovementDataProvider._initNoteJumpMovementSpeed + _variableMovementDataProvider._relativeNoteJumpSpeedInterpolation.GetValue(songTime);
            return _variableMovementDataProvider._initNoteJumpMovementSpeed > 0
                ? Mathf.Max(noteJumpSpeed, VariableMovementDataProvider.kMinNoteJumpMovementSpeed)
                : Mathf.Min(noteJumpSpeed, -VariableMovementDataProvider.kMinNoteJumpMovementSpeed);
        }
    }
}

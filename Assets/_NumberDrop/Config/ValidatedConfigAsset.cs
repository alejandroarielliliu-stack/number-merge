using System.Collections.Generic;
using UnityEngine;

namespace NumberDrop.Config
{
    public abstract class ValidatedConfigAsset : ScriptableObject
    {
        public abstract void CollectValidationErrors(List<string> errors);

        public bool TryValidate(out string[] errors)
        {
            List<string> collected = new List<string>();
            CollectValidationErrors(collected);
            errors = collected.ToArray();
            return errors.Length == 0;
        }

        protected virtual void OnValidate()
        {
            string[] errors;
            if (TryValidate(out errors))
            {
                return;
            }

            for (int i = 0; i < errors.Length; i++)
            {
                Debug.LogError(name + ": " + errors[i], this);
            }
        }
    }
}

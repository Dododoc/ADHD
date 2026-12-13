// FlowFinal – 2abedf91. Kept separate from the eye-tracking experiments.
namespace FlowFinalOriginal
{
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class OriginalMediaArtFlow
{
    // The coroutine can move to the next cut before a LateUpdate observes
    // the previous cut's last frame, including when the operator skips it.
    partial void NotifyLowerCutComplete(string cutId) => lower.RecordLinkEnd(cutId);
}
}

//using System;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.UI;
//using DG.Tweening;
//using TutorialFramework.Core;
//using TutorialFramework.RuntimeComponents;

//namespace TutorialFramework.Actions
//{
//    [Serializable]
//    public struct SecondaryMoveTarget
//    {
//        [Tooltip("Object ID in TutorialObjectRegistry to move.")]
//        public string targetObjectId;

//        [Tooltip("Target local position to move towards (e.g. 0,0,0 for center).")]
//        public Vector3 targetLocalPosition;

//        [Tooltip("Optional destination object ID to match position.")]
//        public string destinationObjectId;

//        public float duration;
//        public Ease easeType;
//    }

//    [Serializable]
//    public class TouchAction : TutorialAction
//    {
//        [Header("Click / Touch Trigger Target")]
//        [Tooltip("Object ID of the Button, Screw, or Interactable clicked.")]
//        public string targetObjectId;

//        [Header("Primary Movement (Optional: moves the clicked object itself)")]
//        public string destinationObjectId;
//        public Vector3 targetPosition = Vector3.zero;
//        public Vector3 moveOffset = Vector3.zero;
//        public float moveDuration = 0.5f;
//        public Ease easeType = Ease.OutQuad;
//        public bool isLocalMovement = false;
//        public bool matchDestinationRotation = false;

//        [Header("Secondary Objects To Move (e.g. Centering Needles on Click)")]
//        [Tooltip("List of other objects (like Top & Bottom needles) to animate to center when this button is clicked.")]
//        public List<SecondaryMoveTarget> secondaryObjectsToMove = new List<SecondaryMoveTarget>();

//        [Header("Object Toggles on Touch (Immediately when clicked)")]
//        public List<string> objectsToEnableOnTouch = new List<string>();
//        public List<string> objectsToDisableOnTouch = new List<string>();

//        [Header("Object Toggles on Complete (After movement finishes)")]
//        public List<string> objectsToEnableOnComplete = new List<string>();
//        public List<string> objectsToDisableOnComplete = new List<string>();

//        [Header("UI Instructions")]
//        public string instructionText;

//        public override void Execute(TutorialContext context, Action onComplete)
//        {
//            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
//            {
//                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);
//            }

//            var target = TutorialObjectRegistry.Get(targetObjectId);
//            if (target == null)
//            {
//                Debug.LogWarning($"[TouchAction] Target object '{targetObjectId}' not found in registry!");
//                onComplete?.Invoke();
//                return;
//            }

//            target.transform.DOKill();
//            var lingeringDrag = target.GetComponent<DraggableObject>();
//            if (lingeringDrag != null)
//            {
//                lingeringDrag.Teardown();
//            }

//            Debug.Log($"[TouchAction] Slide started -> Waiting for click on '{targetObjectId}' (GameObject: '{target.name}')");

//            var uiBtn = target.GetComponent<Button>();
//            if (uiBtn != null)
//            {
//                uiBtn.onClick.AddListener(() =>
//                {
//                    uiBtn.onClick.RemoveAllListeners();
//                    PerformAction(target, onComplete);
//                });
//                return;
//            }

//            var interactable = target.GetComponent<TouchInteractable>();
//            if (interactable == null)
//            {
//                interactable = target.gameObject.AddComponent<TouchInteractable>();
//            }

//            interactable.EnableTouch(() =>
//            {
//                PerformAction(target, onComplete);
//            });
//        }

//        private void PerformAction(TutorialObject target, Action onComplete)
//        {
//            Debug.Log($"[TouchAction] Object '{targetObjectId}' CLICKED! Performing movements.");

//            ToggleObjects(objectsToEnableOnTouch, true, "Enabled On Touch");
//            ToggleObjects(objectsToDisableOnTouch, false, "Disabled On Touch");

//            Sequence mainSeq = DOTween.Sequence();

//            bool hasPrimaryMove = false;
//            Vector3 endPos = target.transform.position;
//            Vector3 endRot = target.transform.eulerAngles;

//            if (!string.IsNullOrEmpty(destinationObjectId))
//            {
//                var destObj = TutorialObjectRegistry.Get(destinationObjectId);
//                if (destObj != null)
//                {
//                    endPos = isLocalMovement ? destObj.transform.localPosition : destObj.transform.position;
//                    endRot = isLocalMovement ? destObj.transform.localEulerAngles : destObj.transform.eulerAngles;
//                    hasPrimaryMove = true;
//                }
//            }
//            else if (targetPosition != Vector3.zero)
//            {
//                endPos = targetPosition;
//                hasPrimaryMove = true;
//            }
//            else if (moveOffset != Vector3.zero)
//            {
//                endPos = isLocalMovement 
//                    ? target.transform.localPosition + moveOffset 
//                    : target.transform.position + moveOffset;
//                hasPrimaryMove = true;
//            }

//            if (hasPrimaryMove && moveDuration > 0)
//            {
//                if (isLocalMovement)
//                {
//                    mainSeq.Join(target.transform.DOLocalMove(endPos, moveDuration).SetEase(easeType));
//                    if (matchDestinationRotation)
//                        mainSeq.Join(target.transform.DOLocalRotate(endRot, moveDuration).SetEase(easeType));
//                }
//                else
//                {
//                    mainSeq.Join(target.transform.DOMove(endPos, moveDuration).SetEase(easeType));
//                    if (matchDestinationRotation)
//                        mainSeq.Join(target.transform.DORotate(endRot, moveDuration).SetEase(easeType));
//                }
//            }

//            if (secondaryObjectsToMove != null && secondaryObjectsToMove.Count > 0)
//            {
//                foreach (var sec in secondaryObjectsToMove)
//                {
//                    var secObj = TutorialObjectRegistry.Get(sec.targetObjectId);
//                    if (secObj == null)
//                    {
//                        Debug.LogWarning($"[TouchAction] Secondary target object '{sec.targetObjectId}' not found in registry!");
//                        continue;
//                    }

//                    Vector3 targetPos = sec.targetLocalPosition;
//                    if (!string.IsNullOrEmpty(sec.destinationObjectId))
//                    {
//                        var dest = TutorialObjectRegistry.Get(sec.destinationObjectId);
//                        if (dest != null) targetPos = dest.transform.localPosition;
//                    }

//                    float dur = sec.duration > 0 ? sec.duration : 0.8f;
//                    Ease ease = sec.easeType != Ease.Unset ? sec.easeType : Ease.OutQuad;

//                    var rt = secObj.GetComponent<RectTransform>();
//                    if (rt != null)
//                    {
//                        mainSeq.Join(rt.DOAnchorPos(targetPos, dur).SetEase(ease));
//                    }
//                    else
//                    {
//                        mainSeq.Join(secObj.transform.DOLocalMove(targetPos, dur).SetEase(ease));
//                    }
//                }
//            }

//            if (mainSeq.Duration() > 0)
//            {
//                mainSeq.OnComplete(() =>
//                {
//                    ToggleObjects(objectsToEnableOnTouch, false, "Hide Temporary Touch Hints");
//                    ToggleObjects(objectsToEnableOnComplete, true, "Enabled On Complete");
//                    ToggleObjects(objectsToDisableOnComplete, false, "Disabled On Complete");
//                    onComplete?.Invoke();
//                });
//            }
//            else
//            {
//                ToggleObjects(objectsToEnableOnTouch, false, "Hide Temporary Touch Hints");
//                ToggleObjects(objectsToEnableOnComplete, true, "Enabled On Complete");
//                ToggleObjects(objectsToDisableOnComplete, false, "Disabled On Complete");
//                onComplete?.Invoke();
//            }
//        }

//        private void ToggleObjects(List<string> objectIds, bool activeState, string logContext)
//        {
//            if (objectIds == null) return;
//            foreach (var id in objectIds)
//            {
//                if (string.IsNullOrWhiteSpace(id)) continue;
//                var obj = TutorialObjectRegistry.Get(id);
//                if (obj != null)
//                {
//                    obj.gameObject.SetActive(activeState);
//                }
//            }
//        }

//        public override void ResetAction(TutorialContext context)
//        {
//            var target = TutorialObjectRegistry.Get(targetObjectId);
//            if (target != null)
//            {
//                var interactable = target.GetComponent<TouchInteractable>();
//                if (interactable != null) interactable.DisableTouch();
//            }

//            // Clean up temporary touch hints
//            ToggleObjects(objectsToEnableOnTouch, false, "Cleanup Temporary Touch Hints");
//        }

//        public override void FastForward(TutorialContext context)
//        {
//            ResetAction(context);

//            // Maintain only completed objects
//            ToggleObjects(objectsToEnableOnComplete, true, "Completed FastForward Enable");
//            ToggleObjects(objectsToDisableOnComplete, false, "Completed FastForward Disable");
//        }
//    }
//}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    [Serializable]
    public struct SecondaryMoveTarget
    {
        [Tooltip("Object ID in TutorialObjectRegistry to move.")]
        public string targetObjectId;

        [Tooltip("Target local position to move towards.")]
        public Vector3 targetLocalPosition;

        [Tooltip("Optional destination object ID. If assigned, its position will be used.")]
        public string destinationObjectId;

        public float duration;
        public Ease easeType;
    }

    [Serializable]
    public class TouchAction : TutorialAction
    {
        // ============================================================
        // BUTTON / TOUCH TRIGGER
        // ============================================================

        [Header("Click / Touch Trigger Target")]

        [Tooltip("TutorialObject ID of the Button / Screw / Interactable.")]
        public string targetObjectId;


        // ============================================================
        // OBJECT TO CONTROL
        // ============================================================

        [Header("Object To Control")]

        [Tooltip("TutorialObject ID of the object that will Move / Rotate.")]
        public string objectToControlId;


        // ============================================================
        // ENABLE OBJECT
        // ============================================================

        [Header("Enable Object On Touch")]

        [Tooltip("Enable another object when the button is pressed.")]
        public bool enableObjectOnTouch = false;

        [Tooltip("TutorialObject ID of the object to enable.")]
        public string enableObjectId;


        // ============================================================
        // MOVEMENT
        // ============================================================

        [Header("Movement")]

        [Tooltip("Move the controlled object when the button is pressed.")]
        public bool moveOnTouch = false;

        [Tooltip("Target Transform for movement.")]
        public Transform targetTransform;

        [Tooltip("If enabled, move to Target Transform position.")]
        public bool moveToTargetTransform = false;

        [Tooltip("Optional destination TutorialObject ID.")]
        public string destinationObjectId;

        [Tooltip("Manual target position.")]
        public Vector3 targetPosition = Vector3.zero;

        [Tooltip("Position offset.")]
        public Vector3 moveOffset = Vector3.zero;

        [Tooltip("Movement duration.")]
        public float moveDuration = 0.5f;

        [Tooltip("Movement ease.")]
        public Ease easeType = Ease.OutQuad;

        [Tooltip("Use local position instead of world position.")]
        public bool isLocalMovement = false;
        // ============================================================
        // ROTATION
        // ============================================================

        [Header("Rotation On Touch")]

        [Tooltip("Rotate the controlled object when the button is pressed.")]
        public bool rotateOnTouch = false;

        [Tooltip("Rotate to Target Transform rotation.")]
        public bool rotateToTargetTransform = false;

        [Tooltip("Manual Euler rotation.")]
        public Vector3 targetRotation = Vector3.zero;

        [Tooltip("Rotation duration.")]
        public float rotationDuration = 0.5f;

        [Tooltip("Rotation ease.")]
        public Ease rotationEaseType = Ease.OutQuad;

        [Tooltip("Use local rotation instead of world rotation.")]
        public bool isLocalRotation = false;


        // ============================================================
        // SECONDARY OBJECTS
        // ============================================================

        [Header("Secondary Objects To Move")]

        [Tooltip("Other objects that should move when the button is pressed.")]
        public List<SecondaryMoveTarget> secondaryObjectsToMove =
            new List<SecondaryMoveTarget>();


        // ============================================================
        // OBJECT TOGGLES
        // ============================================================

        [Header("Object Toggles On Touch")]

        [Tooltip("Objects to enable immediately when button is pressed.")]
        public List<string> objectsToEnableOnTouch =
            new List<string>();

        [Tooltip("Objects to disable immediately when button is pressed.")]
        public List<string> objectsToDisableOnTouch =
            new List<string>();


        [Header("Object Toggles On Complete")]

        [Tooltip("Objects to enable after movement/rotation finishes.")]
        public List<string> objectsToEnableOnComplete =
            new List<string>();

        [Tooltip("Objects to disable after movement/rotation finishes.")]
        public List<string> objectsToDisableOnComplete =
            new List<string>();


        // ============================================================
        // UI INSTRUCTION
        // ============================================================

        [Header("UI Instructions")]

        [TextArea]
        public string instructionText;


        // ============================================================
        // EXECUTE
        // ============================================================

        public override void Execute(
            TutorialContext context,
            Action onComplete)
        {
            // --------------------------------------------------------
            // SHOW INSTRUCTION
            // --------------------------------------------------------

            if (!string.IsNullOrEmpty(instructionText) &&
                context != null &&
                context.UI != null)
            {
                context.UI.SetActionInstruction(
                    instructionText,
                    ActionInstructionType.Touch
                );
            }


            // --------------------------------------------------------
            // GET BUTTON / TOUCH OBJECT
            // --------------------------------------------------------

            TutorialObject target =
                TutorialObjectRegistry.Get(targetObjectId);

            if (target == null)
            {
                Debug.LogWarning(
                    $"[TouchAction] Target object '{targetObjectId}' not found in registry!"
                );

                onComplete?.Invoke();
                return;
            }


            Debug.Log(
                $"[TouchAction] Waiting for click on '{targetObjectId}' " +
                $"(GameObject: '{target.gameObject.name}')"
            );


            // --------------------------------------------------------
            // GET CONTROLLED OBJECT
            // --------------------------------------------------------

            TutorialObject controlledObject = null;

            if (!string.IsNullOrEmpty(objectToControlId))
            {
                controlledObject =
                    TutorialObjectRegistry.Get(objectToControlId);

                if (controlledObject == null)
                {
                    Debug.LogWarning(
                        $"[TouchAction] Controlled object '{objectToControlId}' not found!"
                    );
                }
            }


            // --------------------------------------------------------
            // GET ENABLE OBJECT
            // --------------------------------------------------------

            TutorialObject objectToEnable = null;

            if (enableObjectOnTouch &&
                !string.IsNullOrEmpty(enableObjectId))
            {
                objectToEnable =
                    TutorialObjectRegistry.Get(enableObjectId);

                if (objectToEnable == null)
                {
                    Debug.LogWarning(
                        $"[TouchAction] Enable object '{enableObjectId}' not found!"
                    );
                }
            }


            // --------------------------------------------------------
            // CLEAN OLD TWEENS
            // --------------------------------------------------------

            target.transform.DOKill();

            if (controlledObject != null)
            {
                controlledObject.transform.DOKill();
            }


            // --------------------------------------------------------
            // REMOVE LINGERING DRAG
            // --------------------------------------------------------

            DraggableObject lingeringDrag =
                target.gameObject.GetComponent<DraggableObject>();

            if (lingeringDrag != null)
            {
                lingeringDrag.Teardown();
            }

            // ========================================================
            // UI BUTTON
            // ========================================================

            Button uiBtn =
                target.gameObject.GetComponent<Button>();

            if (uiBtn != null)
            {
                uiBtn.onClick.AddListener(() =>
                {
                    uiBtn.onClick.RemoveAllListeners();

                    PerformAction(
                        target,
                        controlledObject,
                        objectToEnable,
                        onComplete
                    );
                });

                return;
            }


            // ========================================================
            // TOUCH INTERACTABLE
            // ========================================================

            TouchInteractable interactable =
                target.gameObject.GetComponent<TouchInteractable>();

            if (interactable == null)
            {
                interactable =
                    target.gameObject.AddComponent<TouchInteractable>();
            }

            interactable.EnableTouch(() =>
            {
                PerformAction(
                    target,
                    controlledObject,
                    objectToEnable,
                    onComplete
                );
            });
        }


        // ============================================================
        // PERFORM ACTION
        // ============================================================

        private void PerformAction(
            TutorialObject target,
            TutorialObject controlledObject,
            TutorialObject objectToEnable,
            Action onComplete)
        {
            Debug.Log(
                $"[TouchAction] Button '{targetObjectId}' CLICKED!"
            );


            // ========================================================
            // ENABLE SINGLE OBJECT BY ID
            // ========================================================

            if (enableObjectOnTouch &&
                objectToEnable != null)
            {
                objectToEnable.gameObject.SetActive(true);

                Debug.Log(
                    $"[TouchAction] Enabled object: '{enableObjectId}'"
                );
            }


            // ========================================================
            // ENABLE OBJECT LIST
            // ========================================================

            ToggleObjects(
                objectsToEnableOnTouch,
                true,
                "Enabled On Touch"
            );


            // ========================================================
            // DISABLE OBJECT LIST
            // ========================================================

            ToggleObjects(
                objectsToDisableOnTouch,
                false,
                "Disabled On Touch"
            );


            // ========================================================
            // CREATE DOTWEEN SEQUENCE
            // ========================================================

            Sequence mainSeq = DOTween.Sequence();

            bool hasAnimation = false;


            // ========================================================
            // MOVEMENT
            // ========================================================

            if (moveOnTouch &&
                controlledObject != null)
            {
                Vector3 endPos =
                    controlledObject.transform.position;

                bool hasTargetPosition = false;


                // ----------------------------------------------------
                // TARGET TRANSFORM
                // ----------------------------------------------------

                if (moveToTargetTransform &&
                    targetTransform != null)
                {
                    endPos =
                        isLocalMovement
                            ? targetTransform.localPosition
                            : targetTransform.position;

                    hasTargetPosition = true;
                }


                // ----------------------------------------------------
                // DESTINATION OBJECT ID
                // ----------------------------------------------------

                else if (!string.IsNullOrEmpty(destinationObjectId))
                {
                    TutorialObject destination =
                        TutorialObjectRegistry.Get(
                            destinationObjectId
                        );

                    if (destination != null)
                    {
                        endPos =
                            isLocalMovement
                                ? destination.transform.localPosition
                                : destination.transform.position;

                        hasTargetPosition = true;
                    }
                    else
                    {
                        Debug.LogWarning(
                            $"[TouchAction] Destination object '{destinationObjectId}' not found!"
                        );
                    }
                }


                // ----------------------------------------------------
                // MANUAL POSITION
                // ----------------------------------------------------

                else
                {
                    endPos = targetPosition;
                    hasTargetPosition = true;
                }


                // ----------------------------------------------------
                // APPLY OFFSET
                // ----------------------------------------------------

                if (hasTargetPosition)
                {
                    endPos += moveOffset;


                    if (moveDuration > 0)
                    {
                        if (isLocalMovement)
                        {
                            mainSeq.Join(
                                controlledObject.transform
                                    .DOLocalMove(
                                        endPos,
                                        moveDuration
                                    )
                                    .SetEase(easeType)
                            );
                        }
                        else
                        {
                            mainSeq.Join(
                                controlledObject.transform
                                    .DOMove(
                                        endPos,
                                        moveDuration
                                    )
                                    .SetEase(easeType)
                            );
                        }

                        hasAnimation = true;
                    }
                    else
                    {
                        if (isLocalMovement)
                        {
                            controlledObject.transform.localPosition =
                                endPos;
                        }
                        else
                        {
                            controlledObject.transform.position =
                                endPos;
                        }
                    }
                }
            }


            // ========================================================
            // ROTATION
            // ========================================================

            if (rotateOnTouch &&
                controlledObject != null)
            {
                Vector3 endRotation =
                    controlledObject.transform.eulerAngles;


                // ----------------------------------------------------
                // TARGET TRANSFORM ROTATION
                // ----------------------------------------------------

                if (rotateToTargetTransform &&
                    targetTransform != null)
                {
                    endRotation =
                        isLocalRotation
                            ? targetTransform.localEulerAngles
                            : targetTransform.eulerAngles;
                }


                // ----------------------------------------------------
                // MANUAL ROTATION
                // ----------------------------------------------------

                else
                {
                    endRotation = targetRotation;
                }


                // ----------------------------------------------------
                // APPLY ROTATION
                // ----------------------------------------------------

                if (rotationDuration > 0)
                {
                    if (isLocalRotation)
                    {
                        mainSeq.Join(
                            controlledObject.transform
                                .DOLocalRotate(
                                    endRotation,
                                    rotationDuration
                                )
                                .SetEase(rotationEaseType)
                        );
                    }
                    else
                    {
                        mainSeq.Join(
                            controlledObject.transform
                                .DORotate(
                                    endRotation,
                                    rotationDuration
                                )
                                .SetEase(rotationEaseType)
                        );
                    }

                    hasAnimation = true;
                }
                else
                {
                    if (isLocalRotation)
                    {
                        controlledObject.transform.localEulerAngles =
                            endRotation;
                    }
                    else
                    {
                        controlledObject.transform.eulerAngles =
                            endRotation;
                    }
                }
            }


            // ========================================================
            // SECONDARY OBJECT MOVEMENT
            // ========================================================

            if (secondaryObjectsToMove != null &&
                secondaryObjectsToMove.Count > 0)
            {
                foreach (SecondaryMoveTarget sec
                         in secondaryObjectsToMove)
                {
                    if (string.IsNullOrEmpty(sec.targetObjectId))
                        continue;


                    TutorialObject secObj =
                        TutorialObjectRegistry.Get(
                            sec.targetObjectId
                        );

                    if (secObj == null)
                    {
                        Debug.LogWarning(
                            $"[TouchAction] Secondary object '{sec.targetObjectId}' not found!"
                        );

                        continue;
                    }


                    Vector3 targetPos =
                        sec.targetLocalPosition;


                    // ------------------------------------------------
                    // DESTINATION OBJECT
                    // ------------------------------------------------

                    if (!string.IsNullOrEmpty(
                        sec.destinationObjectId))
                    {
                        TutorialObject destination =
                            TutorialObjectRegistry.Get(
                                sec.destinationObjectId
                            );

                        if (destination != null)
                        {
                            targetPos =
                                destination.transform.localPosition;
                        }
                    }


                    float duration =
                        sec.duration > 0
                            ? sec.duration
                            : 0.8f;


                    Ease ease =
                        sec.easeType != Ease.Unset
                            ? sec.easeType
                            : Ease.OutQuad;


                    RectTransform rect =
                        secObj.gameObject.GetComponent<RectTransform>();


                    if (rect != null)
                    {
                        mainSeq.Join(
                            rect
                                .DOAnchorPos(
                                    targetPos,
                                    duration
                                )
                                .SetEase(ease)
                        );
                    }
                    else
                    {
                        mainSeq.Join(
                            secObj.transform
                                .DOLocalMove(
                                    targetPos,
                                    duration
                                )
                                .SetEase(ease)
                        );
                    }


                    hasAnimation = true;
                }
            }


            // ========================================================
            // COMPLETE
            // ========================================================

            if (hasAnimation)
            {
                mainSeq.OnComplete(() =>
                {
                    FinishAction(onComplete);
                });
            }
            else
            {
                FinishAction(onComplete);
            }
        }


        // ============================================================
        // FINISH ACTION
        // ============================================================

        private void FinishAction(Action onComplete)
        {
            // Hide temporary touch objects
            ToggleObjects(
                objectsToEnableOnTouch,
                false,
                "Hide Temporary Touch Objects"
            );


            // Enable completed objects
            ToggleObjects(
                objectsToEnableOnComplete,
                true,
                "Enabled On Complete"
            );


            // Disable completed objects
            ToggleObjects(
                objectsToDisableOnComplete,
                false,
                "Disabled On Complete"
            );


            onComplete?.Invoke();
        }
// ============================================================
        // TOGGLE OBJECTS BY ID
        // ============================================================

        private void ToggleObjects(
            List<string> objectIds,
            bool activeState,
            string logContext)
        {
            if (objectIds == null)
                return;


            foreach (string id in objectIds)
            {
                if (string.IsNullOrWhiteSpace(id))
                    continue;


                TutorialObject obj =
                    TutorialObjectRegistry.Get(id);


                if (obj != null)
                {
                    obj.gameObject.SetActive(activeState);

                    Debug.Log(
                        $"[TouchAction] {logContext}: '{id}' -> {activeState}"
                    );
                }
                else
                {
                    Debug.LogWarning(
                        $"[TouchAction] {logContext}: Object '{id}' not found!"
                    );
                }
            }
        }


        // ============================================================
        // RESET ACTION
        // ============================================================

        public override void ResetAction(
            TutorialContext context)
        {
            // --------------------------------------------------------
            // KILL CONTROLLED OBJECT TWEEN
            // --------------------------------------------------------

            if (!string.IsNullOrEmpty(objectToControlId))
            {
                TutorialObject controlledObject =
                    TutorialObjectRegistry.Get(
                        objectToControlId
                    );

                if (controlledObject != null)
                {
                    controlledObject.transform.DOKill();
                }
            }


            // --------------------------------------------------------
            // KILL TARGET TWEEN
            // --------------------------------------------------------

            if (!string.IsNullOrEmpty(targetObjectId))
            {
                TutorialObject target =
                    TutorialObjectRegistry.Get(
                        targetObjectId
                    );

                if (target != null)
                {
                    target.transform.DOKill();


                    // Disable touch
                    TouchInteractable interactable =
                        target.gameObject.GetComponent<TouchInteractable>();

                    if (interactable != null)
                    {
                        interactable.DisableTouch();
                    }


                    // Remove Button listeners
                    Button button =
                        target.gameObject.GetComponent<Button>();

                    if (button != null)
                    {
                        button.onClick.RemoveAllListeners();
                    }
                }
            }


            // --------------------------------------------------------
            // CLEAN TEMPORARY OBJECTS
            // --------------------------------------------------------

            ToggleObjects(
                objectsToEnableOnTouch,
                false,
                "Cleanup Temporary Touch Objects"
            );
        }


        // ============================================================
        // FAST FORWARD
        // ============================================================

        public override void FastForward(
            TutorialContext context)
        {
            ResetAction(context);


            // --------------------------------------------------------
            // ENABLE OBJECT BY ID
            // --------------------------------------------------------

            if (enableObjectOnTouch &&
                !string.IsNullOrEmpty(enableObjectId))
            {
                TutorialObject obj =
                    TutorialObjectRegistry.Get(
                        enableObjectId
                    );

                if (obj != null)
                {
                    obj.gameObject.SetActive(true);
                }
            }


            // --------------------------------------------------------
            // ENABLE COMPLETED OBJECTS
            // --------------------------------------------------------

            ToggleObjects(
                objectsToEnableOnComplete,
                true,
                "FastForward Enable"
            );


            // --------------------------------------------------------
            // DISABLE COMPLETED OBJECTS
            // --------------------------------------------------------

            ToggleObjects(
                objectsToDisableOnComplete,
                false,
                "FastForward Disable"
            );
        }
    }
}

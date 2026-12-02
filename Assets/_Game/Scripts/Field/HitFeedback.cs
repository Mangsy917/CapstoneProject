using System.Collections.Generic;
using Game.Character;
using Game.UI.Setting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Field
{
    // 공격이 맞았을 때의 타격감 연출 (GameManager에 붙여서 사용)
    // CharacterHitReaction.TargetHit을 받아서 아래 두 가지를 보여줌 (가드는 제외)
    // 1) 히트스톱 흔들림: 히트스톱으로 멈춘 동안 맞은 쪽이 좌우로 떨림 (점점 작아짐)
    // 2) 흰 번쩍: 맞은 쪽 스프라이트가 잠깐 하얗게 칠해짐 (옵션 > 그래픽 설정 > 이펙트를 끄면 안 함)
    // 화면(카메라) 흔들림은 기획서(3-7)대로 넣지 않음
    // - 떨림은 화면을 그리는 동안에만 위치를 옮기고 그린 뒤 바로 되돌림
    //   (캐릭터 위치, 판정, 카메라 이동 계산에는 영향을 주지 않음)
    // - 흰 번쩍과 히트스톱 흔들림은 게임 프레임으로 셈 (슬로우 모션 / KO 멈춤 동안에는 줄지 않음)
    public class HitFeedback : MonoBehaviour
    {
        [Header("히트스톱 흔들림 (맞은 쪽)")]
        [Tooltip("히트스톱으로 멈춘 동안 맞은 쪽이 좌우로 떨리는 거리 (월드 단위). 0이면 떨리지 않음")]
        [SerializeField] private float _hitStopShakeDistance = 0.05f;
        [Tooltip("1초에 좌우로 몇 번 떨리는지")]
        [SerializeField] private float _hitStopShakeRate = 30f;

        [Header("흰 번쩍 (이펙트)")]
        [Tooltip("하얗게 칠할 때 쓸 머티리얼 (H_SpriteFlash 셰이더)")]
        [SerializeField] private Material _flashMaterial;
        [Tooltip("하얗게 보이는 프레임 수 (60프레임 = 1초)")]
        [SerializeField] private int _flashFrames = 3;
        [Tooltip("KO 공격일 때 하얗게 보이는 프레임 수 (KO 멈춤 동안은 줄지 않음)")]
        [SerializeField] private int _knockOutFlashFrames = 6;

        // 하얗게 칠한 스프라이트와 원래 머티리얼, 남은 프레임
        private class FlashTarget
        {
            public SpriteRenderer FlashRenderer;
            public Material OriginalMaterial;
            public int FramesLeft;
            public int HitFrame;
        }

        // 히트스톱 동안 떨리는 캐릭터
        private class ShakingTarget
        {
            public Transform ShakenTransform;
            public int FramesLeft;
            public int ShakeFrames;
            public int HitFrame;
            public Vector3 AppliedOffset; // 화면을 그리는 동안 옮긴 거리 (그린 뒤 되돌림)
        }

        private readonly List<FlashTarget> _flashTargets = new List<FlashTarget>();
        private readonly List<ShakingTarget> _shakingTargets = new List<ShakingTarget>();

        private void OnEnable()
        {
            CharacterHitReaction.TargetHit += PlayHitFeedback;
            RenderPipelineManager.beginCameraRendering += ApplyShakeOffsets;
            RenderPipelineManager.endCameraRendering += RestoreShakeOffsets;
        }

        private void OnDisable()
        {
            CharacterHitReaction.TargetHit -= PlayHitFeedback;
            RenderPipelineManager.beginCameraRendering -= ApplyShakeOffsets;
            RenderPipelineManager.endCameraRendering -= RestoreShakeOffsets;

            for (int i = _flashTargets.Count - 1; i >= 0; i--) EndFlash(i);
            _shakingTargets.Clear();
        }


        private void PlayHitFeedback(GameObject target, HitType hitType, bool isKnockOut)
        {
            if (target == null) return;

            StartHitStopShake(target);
            if (EffectSettings.IsEffectOn) StartFlash(target, isKnockOut ? _knockOutFlashFrames : _flashFrames);
        }

        private void Update()
        {
            // 슬로우 모션 / KO 멈춤 동안 건너뛰는 프레임은 세지 않음
            bool isTickFrame = GameSpeed.IsTickFrame;

            for (int i = _flashTargets.Count - 1; i >= 0; i--)
            {
                FlashTarget flash = _flashTargets[i];
                if (flash.FlashRenderer == null) { _flashTargets.RemoveAt(i); continue; }
                if (!isTickFrame || flash.HitFrame == Time.frameCount) continue;

                flash.FramesLeft--;
                if (flash.FramesLeft <= 0) EndFlash(i);
            }

            for (int i = _shakingTargets.Count - 1; i >= 0; i--)
            {
                ShakingTarget shaking = _shakingTargets[i];
                if (shaking.ShakenTransform == null) { _shakingTargets.RemoveAt(i); continue; }
                if (!isTickFrame || shaking.HitFrame == Time.frameCount) continue;

                shaking.FramesLeft--;
                if (shaking.FramesLeft <= 0) _shakingTargets.RemoveAt(i);
            }
        }

        // ===== 흰 번쩍 =====

        private void StartFlash(GameObject target, int frames)
        {
            if (_flashMaterial == null || frames <= 0) return;
            if (!target.TryGetComponent(out SpriteRenderer spriteRenderer)) return;

            // 이미 번쩍이는 중이면 남은 프레임만 다시 채움
            foreach (FlashTarget flash in _flashTargets)
            {
                if (flash.FlashRenderer != spriteRenderer) continue;
                flash.FramesLeft = Mathf.Max(flash.FramesLeft, frames);
                flash.HitFrame = Time.frameCount;
                return;
            }

            _flashTargets.Add(new FlashTarget
            {
                FlashRenderer = spriteRenderer,
                OriginalMaterial = spriteRenderer.sharedMaterial,
                FramesLeft = frames,
                HitFrame = Time.frameCount,
            });
            spriteRenderer.sharedMaterial = _flashMaterial;
        }

        private void EndFlash(int index)
        {
            FlashTarget flash = _flashTargets[index];
            if (flash.FlashRenderer != null) flash.FlashRenderer.sharedMaterial = flash.OriginalMaterial;
            _flashTargets.RemoveAt(index);
        }

        // ===== 히트스톱 흔들림 =====

        // 맞은 프레임부터 히트스톱이 풀릴 때까지 떨림
        private void StartHitStopShake(GameObject target)
        {
            if (_hitStopShakeDistance <= 0f) return;
            if (!HitStop.IsStoppedNextFrame(target.transform)) return; // 히트스톱이 없는 공격(장풍)은 떨리지 않음

            int frames = GetHitStopFramesLeft(target);
            foreach (ShakingTarget shaking in _shakingTargets)
            {
                if (shaking.ShakenTransform != target.transform) continue;
                shaking.FramesLeft = frames;
                shaking.ShakeFrames = frames;
                shaking.HitFrame = Time.frameCount;
                return;
            }

            _shakingTargets.Add(new ShakingTarget
            {
                ShakenTransform = target.transform,
                FramesLeft = frames,
                ShakeFrames = frames,
                HitFrame = Time.frameCount,
            });
        }

        private static int GetHitStopFramesLeft(GameObject target)
        {
            return target.TryGetComponent(out HitStop hitStop) ? hitStop.FramesLeft : 0;
        }

        // ===== 그리는 동안만 위치 옮기기 =====

        private void ApplyShakeOffsets(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game) return;

            // 맞은 쪽 떨림: 좌우로 번갈아 움직이고 끝날수록 작아짐
            int side = Mathf.FloorToInt(Time.unscaledTime * _hitStopShakeRate) % 2 == 0 ? 1 : -1;
            foreach (ShakingTarget shaking in _shakingTargets)
            {
                if (shaking.ShakenTransform == null) continue;
                float strength = (float)shaking.FramesLeft / Mathf.Max(1, shaking.ShakeFrames);
                shaking.AppliedOffset = new Vector3(side * _hitStopShakeDistance * strength, 0f, 0f);
                shaking.ShakenTransform.position += shaking.AppliedOffset;
            }
        }

        private void RestoreShakeOffsets(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game) return;

            foreach (ShakingTarget shaking in _shakingTargets)
            {
                if (shaking.ShakenTransform != null) shaking.ShakenTransform.position -= shaking.AppliedOffset;
                shaking.AppliedOffset = Vector3.zero;
            }
        }
    }
}

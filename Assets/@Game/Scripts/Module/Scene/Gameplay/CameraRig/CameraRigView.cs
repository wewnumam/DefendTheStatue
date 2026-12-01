using Agate.MVC.Base;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectTA.Module.CameraRig
{
    /// <summary>
    /// Camera follow and zoom. Cinemachine already does the follow when a CinemachineCamera is wired,
    /// so the rig only pushes its lens size; with no CinemachineCamera it falls back to a plain
    /// position lerp so the rig still behaves if the package is removed.
    /// </summary>
    public class CameraRigView : BaseView
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private CinemachineCamera _cinemachineCamera;
        [SerializeField] private Transform _followTarget;
        [SerializeField] private float _followLerp = 0.1f;
        [SerializeField] private float _zoomLerp = 0.1f;

        /// <summary>GDD §11: select mode pans the lens with WASD while the pawn stands still.</summary>
        [SerializeField] private float _selectPanSpeed = 220f;

        private float _targetSize;
        private bool _selectMode;
        private bool _cinemachineWasEnabled;
        private Vector2 _panOffset;
        private Vector3 _selectAnchor;

        public float CurrentSize => _camera != null ? _camera.orthographicSize : 0f;

        public void SetFollowTarget(Transform target)
        {
            _followTarget = target;
        }

        public void SetZoomTarget(float size)
        {
            _targetSize = size;
        }

        /// <summary>
        /// Cinemachine fights a manual pan, so select mode parks it and the rig owns the transform for
        /// the duration; leaving select mode hands the follow back exactly as it was.
        /// </summary>
        public void SetSelectMode(bool isSelectMode)
        {
            if (_selectMode == isSelectMode)
            {
                return;
            }

            _selectMode = isSelectMode;
            if (isSelectMode)
            {
                _panOffset = Vector2.zero;
                _selectAnchor = _camera != null ? _camera.transform.position : Vector3.zero;
                if (_cinemachineCamera != null)
                {
                    _cinemachineWasEnabled = _cinemachineCamera.enabled;
                    _cinemachineCamera.enabled = false;
                }

                return;
            }

            if (_cinemachineCamera != null)
            {
                _cinemachineCamera.enabled = _cinemachineWasEnabled;
            }
        }

        private void LateUpdate()
        {
            if (_targetSize <= 0f)
            {
                return;
            }

            // Frame-rate independent: the serialized value stays "fraction per 60 fps frame", so the
            // pull-back takes the same wall time on any refresh rate instead of snapping on fast machines.
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp(_zoomLerp, 0.001f, 0.999f), Time.unscaledDeltaTime * 60f);

            if (_cinemachineCamera != null && !_selectMode)
            {
                LensSettings lens = _cinemachineCamera.Lens;
                lens.OrthographicSize = Mathf.Lerp(lens.OrthographicSize, _targetSize, k);
                _cinemachineCamera.Lens = lens;
                return;
            }

            if (_camera == null)
            {
                return;
            }

            _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, _targetSize, k);

            if (_selectMode)
            {
                Keyboard keyboard = Keyboard.current;
                float panSpeed = _selectPanSpeed > 0f ? _selectPanSpeed : 220f;
                if (keyboard != null)
                {
                    Vector2 input = Vector2.zero;
                    if (keyboard.aKey.isPressed) input.x -= 1f;
                    if (keyboard.dKey.isPressed) input.x += 1f;
                    if (keyboard.sKey.isPressed) input.y -= 1f;
                    if (keyboard.wKey.isPressed) input.y += 1f;
                    if (input.sqrMagnitude > 0f)
                    {
                        _panOffset += input.normalized * (panSpeed * Time.unscaledDeltaTime);
                    }
                }

                Vector3 anchor = _followTarget != null ? _followTarget.position : _selectAnchor;
                Vector3 position = _camera.transform.position;
                _camera.transform.position = new Vector3(
                    anchor.x + _panOffset.x, anchor.y + _panOffset.y, position.z);
                return;
            }

            if (_followTarget != null)
            {
                Vector3 position = _camera.transform.position;
                Vector3 target = _followTarget.position;
                target.z = position.z;
                float follow = 1f - Mathf.Pow(1f - Mathf.Clamp(_followLerp, 0.001f, 0.999f), Time.unscaledDeltaTime * 60f);
                _camera.transform.position = Vector3.Lerp(position, target, follow);
            }
        }
    }
}

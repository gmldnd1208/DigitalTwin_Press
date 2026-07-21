using UnityEngine;





namespace UnityFactorySceneHDRP
{
	public class CameraMove : MonoBehaviour
	{
		[SerializeField] private CharacterController _characterController;
		[SerializeField] private Transform _playerRoot;
		[SerializeField] private Transform _camera;

		[Space(10)]
		[SerializeField] private float _moveSpeed = 2;
		[SerializeField] private float _rotateSpeed = 2;

		[Space(10)]
		[SerializeField] private float _minWorldY;

		[Space(10)]
		[SerializeField] private KeyCode _topViewKey = KeyCode.T;
		[SerializeField] private float _topViewStartHeight = 60;
		[SerializeField] private float _topViewZoomSpeed = 10;
		[SerializeField] private float _topViewCutAltitude = 6;
		[SerializeField] private float _topViewFieldOfView = 60;
		[SerializeField] private GameObject[] _hideInTopView;


		private float _yaw = 0;
		private float _tilt = 0;
		private bool _isRunning = false;
		private bool _isWalkMode = true;

		private bool _isTopView = false;
		private Vector3 _topViewAnchor;
		private Vector3 _rootPosBeforeTopView;
		private Vector3 _camPosBeforeTopView;
		private float _tiltBeforeTopView;
		private Camera _cameraComponent;
		private float _nearClipBeforeTopView;
		private float _fovBeforeTopView;
		private bool _physicalBeforeTopView;




		private void Awake()
		{
			_yaw = _playerRoot.eulerAngles.y;
			_tilt = _camera.localEulerAngles.x;

			_cameraComponent = _camera.GetComponent<Camera>();
			if(_cameraComponent == null)
				_cameraComponent = _camera.GetComponentInChildren<Camera>();
		}



		private void Update()
		{
			// Top view
			if(Input.GetKeyDown(_topViewKey))
			{
				_isTopView = !_isTopView;
				if(_isTopView)
					EnterTopView();
				else
					ExitTopView();
			}

			if(_isTopView)
			{
				UpdateTopView();
				return;
			}

			// Rotate
			if(Input.GetMouseButton(1))
			{
				_yaw  += Input.GetAxis("Mouse X") * _rotateSpeed;
				_tilt -= Input.GetAxis("Mouse Y") * _rotateSpeed;

				_tilt = Mathf.Clamp(_tilt, -89, 89);

				_playerRoot.eulerAngles = new Vector3(0, _yaw, 0);
				_camera.localEulerAngles = new Vector3(_tilt, 0, 0);
			}

			// Move
			Vector3 dir = new Vector3(Input.GetAxis("Horizontal"), 0 , Input.GetAxis("Vertical"));
			float height = Mathf.Max(0, _camera.localPosition.y + ((Input.GetKey(KeyCode.Q) ? -_moveSpeed : 0) + (Input.GetKey(KeyCode.E) ? _moveSpeed : 0)) * Time.deltaTime);

			if(Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
			{
				_isRunning = !_isRunning;
			}

			if(_isWalkMode)
			{
				dir = Quaternion.Euler(0, _playerRoot.localEulerAngles.y, 0) * dir;
				_characterController.SimpleMove(dir * _moveSpeed * (_isRunning ? 3 : 1));
				_camera.localPosition = new Vector3(0, height, 0);
			}
			else
			{
				dir = Quaternion.Euler(_camera.localEulerAngles.x, _playerRoot.localEulerAngles.y, _camera.localEulerAngles.z) * dir;
				_characterController.Move(dir * _moveSpeed * (_isRunning ? 3 : 1) * Time.deltaTime);
			}

			if(_playerRoot.position.y < _minWorldY)
			{
				Vector3 position = _playerRoot.position;
				position.y = _minWorldY;
				_playerRoot.position = position;
			}

			// Change mode
			if(Input.GetKeyDown(KeyCode.F))
			{
				_isWalkMode = !_isWalkMode;
				if(_isWalkMode)
				{
					_playerRoot.position = new Vector3(_playerRoot.position.x, _minWorldY, _playerRoot.position.z);
					_camera.localPosition = new Vector3(0, 1.5f, 0);
				}
				else
				{
					_playerRoot.position = new Vector3(_playerRoot.position.x, _camera.position.y, _playerRoot.position.z);
					_camera.localPosition = Vector3.zero;
				}
			}
		}



		private void EnterTopView()
		{
			_rootPosBeforeTopView = _playerRoot.position;
			_camPosBeforeTopView = _camera.localPosition;
			_tiltBeforeTopView = _tilt;

			_characterController.enabled = false;
			_camera.localPosition = Vector3.zero;
			_playerRoot.position = new Vector3(_playerRoot.position.x, _topViewStartHeight, _playerRoot.position.z);
			_topViewAnchor = _playerRoot.position;
			_camera.localEulerAngles = new Vector3(90, 0, 0);

			if(_cameraComponent != null)
			{
				_nearClipBeforeTopView = _cameraComponent.nearClipPlane;
				_fovBeforeTopView = _cameraComponent.fieldOfView;
				_physicalBeforeTopView = _cameraComponent.usePhysicalProperties;
				_cameraComponent.usePhysicalProperties = false;
				_cameraComponent.fieldOfView = _topViewFieldOfView;
			}
			UpdateTopViewClipPlane();

			SetTopViewObstaclesVisible(false);
		}

		private void ExitTopView()
		{
			_playerRoot.position = _rootPosBeforeTopView;
			_camera.localPosition = _camPosBeforeTopView;
			_tilt = _tiltBeforeTopView;
			_camera.localEulerAngles = new Vector3(_tilt, 0, 0);
			_characterController.enabled = true;

			if(_cameraComponent != null)
			{
				_cameraComponent.nearClipPlane = _nearClipBeforeTopView;
				_cameraComponent.usePhysicalProperties = _physicalBeforeTopView;
				_cameraComponent.fieldOfView = _fovBeforeTopView;
			}

			SetTopViewObstaclesVisible(true);
		}

		private void UpdateTopViewClipPlane()
		{
			if(_cameraComponent == null)
				return;

			// Clip everything above the cut height so the roof never blocks the view
			_cameraComponent.nearClipPlane = Mathf.Max(0.3f, _playerRoot.position.y - _topViewCutAltitude);
		}

		private void SetTopViewObstaclesVisible(bool visible)
		{
			if(_hideInTopView == null)
				return;

			foreach(GameObject obstacle in _hideInTopView)
			{
				if(obstacle != null)
					obstacle.SetActive(visible);
			}
		}

		private void UpdateTopView()
		{
			// Quadrant views: 1~4 zoom into a quarter of the entry view, 0 returns to the full view
			if(Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
				MoveToQuadrant(1);
			else if(Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
				MoveToQuadrant(2);
			else if(Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
				MoveToQuadrant(3);
			else if(Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
				MoveToQuadrant(4);
			else if(Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
				MoveToQuadrant(0);

			// Rotate around the vertical axis only
			if(Input.GetMouseButton(1))
			{
				_yaw += Input.GetAxis("Mouse X") * _rotateSpeed;
				_playerRoot.eulerAngles = new Vector3(0, _yaw, 0);
			}

			// Pan with WASD, zoom with the scroll wheel
			Vector3 dir = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
			dir = Quaternion.Euler(0, _yaw, 0) * dir;

			Vector3 position = _playerRoot.position + dir * _moveSpeed * (_isRunning ? 3 : 1) * Time.deltaTime;
			position.y = Mathf.Clamp(position.y - Input.GetAxis("Mouse ScrollWheel") * _topViewZoomSpeed, 20, 300);
			_playerRoot.position = position;

			UpdateTopViewClipPlane();
		}

		private void MoveToQuadrant(int quadrant)
		{
			if(quadrant == 0)
			{
				_playerRoot.position = _topViewAnchor;
				UpdateTopViewClipPlane();
				return;
			}

			// Ground area covered by the entry view, from the camera frustum
			float halfHeight = _topViewAnchor.y * Mathf.Tan(_topViewFieldOfView * 0.5f * Mathf.Deg2Rad);
			float halfWidth = halfHeight * (_cameraComponent != null ? _cameraComponent.aspect : 1.78f);

			// 1: top-left, 2: top-right, 3: bottom-left, 4: bottom-right (on screen)
			float offsetX = (quadrant == 1 || quadrant == 3) ? -halfWidth * 0.5f : halfWidth * 0.5f;
			float offsetZ = (quadrant == 1 || quadrant == 2) ? halfHeight * 0.5f : -halfHeight * 0.5f;

			Vector3 offset = Quaternion.Euler(0, _yaw, 0) * new Vector3(offsetX, 0, offsetZ);
			_playerRoot.position = new Vector3(_topViewAnchor.x + offset.x, _topViewAnchor.y * 0.5f, _topViewAnchor.z + offset.z);
			UpdateTopViewClipPlane();
		}
	}
}
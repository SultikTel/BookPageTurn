using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TelmanBook
{
    public class Book : MonoBehaviour
    {
        [SerializeField] private List<PageSpread> _pageSpreads;
        [SerializeField] private RectTransform _leftBase;
        [SerializeField] private RectTransform _rightBase;
        [SerializeField] private RectTransform _intersectionMask;
        [SerializeField] private RectTransform _leftFlippingPage;
        [SerializeField] private RectTransform _rightFlippingPage;
        [SerializeField] private RectTransform _pagesContainer;
        [SerializeField] private GameObject _raycastBlocker;
        [SerializeField] private Image _shadow;
        [SerializeField] private float _flipAnimationDuration = 0.5f;

        private RectTransform _baseRectTransform;
        private Canvas _canvas;
        private int _currentPageSpreadIndex;
        private FlipSide _currentFlipSide;
        private Vector2 _flipRootPoint;
        private float _radius1, _radius2;
        private Vector2 _spineBottom;
        private Vector2 _spineTop;
        private Vector2 _edgeBottomRight;
        private Vector2 _edgeBottomLeft;
        private Vector2 _followPoint;
        private Vector2 _constrainedDragPoint;
        private Vector2 _maskStartPoint;

        private float _shadowStartAlpha;
        private bool _isAnimating;

        private void Awake()
        {
            _baseRectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();

            _shadowStartAlpha = _shadow.color.a;
            _shadow.enabled = false;

            SetPageSpread(_currentPageSpreadIndex);
            _raycastBlocker.SetActive(false);
            CalcFlipCriticalPoints();
            _pagesContainer.SetAsFirstSibling();
        }

        private void Update()
        {
            UpdateBook();
        }

        public void LeftFlippingStarted()
        {
            StartFlipping(FlipSide.LeftToRight);
        }

        public void RightFlippingStarted()
        {
            StartFlipping(FlipSide.RightToLeft);
        }

        public void FlippingEnded()
        {
            if (_currentFlipSide == FlipSide.None || _isAnimating)
                return;

            float bookCenterX = _baseRectTransform.rect.center.x;

            bool success = _currentFlipSide switch
            {
                FlipSide.LeftToRight => _followPoint.x > bookCenterX,
                FlipSide.RightToLeft => _followPoint.x < bookCenterX,
                _ => false
            };

            _isAnimating = true;
            StartCoroutine(AnimateFlipping(success));
        }

        private IEnumerator AnimateFlipping(bool success)
        {
            Vector2 startPoint = _followPoint;
            Vector2 targetPoint = _flipRootPoint;

            if (success)
            {
                Rect rect = _baseRectTransform.rect;

                targetPoint.x = _currentFlipSide switch
                {
                    FlipSide.LeftToRight => rect.xMax,
                    FlipSide.RightToLeft => rect.xMin,
                    _ => targetPoint.x
                };
            }

            float elapsed = 0f;
            float duration = Mathf.Max(_flipAnimationDuration, 0.0001f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / duration);

                if (progress >= 1f)
                    break;

                float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

                _followPoint = Vector2.Lerp(startPoint, targetPoint, easedProgress);

                UpdateBookPoint(_followPoint);
                UpdateShadowAlpha();

                yield return null;
            }

            _followPoint = targetPoint;
            UpdateShadowAlpha();

            FinishFlipping(success);
        }

        private void FinishFlipping(bool success)
        {
            if (success)
            {
                switch (_currentFlipSide)
                {
                    case FlipSide.LeftToRight:
                        _currentPageSpreadIndex--;
                        break;

                    case FlipSide.RightToLeft:
                        _currentPageSpreadIndex++;
                        break;
                }
            }

            _raycastBlocker.SetActive(false);

            Transform parent = _intersectionMask.parent;

            _leftFlippingPage.SetParent(parent, true);
            _leftFlippingPage.SetAsFirstSibling();

            _rightFlippingPage.SetParent(parent, true);
            _rightFlippingPage.SetAsFirstSibling();

            _shadow.rectTransform.SetParent(parent, true);
            _shadow.rectTransform.SetAsFirstSibling();

            _leftFlippingPage.localPosition = _leftBase.localPosition;
            _leftFlippingPage.localRotation = _leftBase.localRotation;
            _leftFlippingPage.localScale = _leftBase.localScale;

            _rightFlippingPage.localPosition = _rightBase.localPosition;
            _rightFlippingPage.localRotation = _rightBase.localRotation;
            _rightFlippingPage.localScale = _rightBase.localScale;

            _currentFlipSide = FlipSide.None;
            _isAnimating = false;

            _shadow.enabled = false;

            _intersectionMask.SetAsFirstSibling();

            SetPageSpread(_currentPageSpreadIndex);
        }

        private void StartFlipping(FlipSide flipSide)
        {
            if (_currentFlipSide != FlipSide.None || _isAnimating)
                return;

            switch (flipSide)
            {
                case FlipSide.LeftToRight:
                    {
                        if (_currentPageSpreadIndex <= 0)
                            return;

                        Expand(_leftFlippingPage, _pageSpreads[_currentPageSpreadIndex].Left);
                        _pageSpreads[_currentPageSpreadIndex].Right.SetParent(_rightBase);
                        _pageSpreads[_currentPageSpreadIndex - 1].Left.SetParent(_leftBase);
                        Expand(_rightFlippingPage, _pageSpreads[_currentPageSpreadIndex - 1].Right);

                        Expand(_rightFlippingPage, _shadow.rectTransform);

                        break;
                    }

                case FlipSide.RightToLeft:
                    {
                        if (_currentPageSpreadIndex >= _pageSpreads.Count - 1)
                            return;

                        _pageSpreads[_currentPageSpreadIndex].Left.SetParent(_leftBase);
                        Expand(_rightFlippingPage, _pageSpreads[_currentPageSpreadIndex].Right);
                        Expand(_leftFlippingPage, _pageSpreads[_currentPageSpreadIndex + 1].Left);
                        _pageSpreads[_currentPageSpreadIndex + 1].Right.SetParent(_rightBase);

                        Expand(_leftFlippingPage, _shadow.rectTransform);

                        break;
                    }
            }

            _raycastBlocker.SetActive(true);

            _currentFlipSide = flipSide;

            Color shadowColor = _shadow.color;
            shadowColor.a = _shadowStartAlpha;
            _shadow.color = shadowColor;
            _shadow.enabled = true;

            Vector2 pointerPosition = Pointer.current != null ? TransformPoint(Pointer.current.position.ReadValue()) : _flipRootPoint;

            _flipRootPoint = GetCurrentDragRootPoint(flipSide);
            _followPoint = pointerPosition;

            _intersectionMask.SetAsLastSibling();

            UpdateRadiuses(_flipRootPoint);
            UpdateBookPoint(_followPoint);
            UpdateShadowAlpha();
        }

        private void Expand(RectTransform parent, RectTransform child)
        {
            child.SetParent(parent);
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.offsetMin = Vector2.zero;
            child.offsetMax = Vector2.zero;
            child.localScale = Vector3.one;
            child.localRotation = Quaternion.identity;
        }

        private void UpdateBook()
        {
            if (_currentFlipSide == FlipSide.None || _isAnimating)
                return;

            Vector2 pointerPosition = Pointer.current != null ? TransformPoint(Pointer.current.position.ReadValue()) : _followPoint;

            _followPoint = Vector2.Lerp(_followPoint, pointerPosition, Time.deltaTime * 10f);

            UpdateBookPoint(_followPoint);
            UpdateShadowAlpha();
        }

        private void UpdateShadowAlpha()
        {
            float width = _baseRectTransform.rect.width;

            float progress = _currentFlipSide switch
            {
                FlipSide.LeftToRight => (_followPoint.x - _flipRootPoint.x) / width,
                FlipSide.RightToLeft => (_flipRootPoint.x - _followPoint.x) / width,
                _ => 0f
            };

            progress = Mathf.Clamp01(progress);

            Color color = _shadow.color;
            color.a = _shadowStartAlpha * (1f - progress);
            _shadow.color = color;
        }

        private void UpdateRadiuses(Vector2 rootPoint)
        {
            _radius1 = Vector2.Distance(rootPoint, _spineBottom);
            _radius2 = Vector2.Distance(rootPoint, _spineTop);
        }

        private void CalcFlipCriticalPoints()
        {
            Rect rect = _baseRectTransform.rect;

            _spineBottom = new Vector2(0, -rect.height / 2);
            _spineTop = new Vector2(0, rect.height / 2);

            _edgeBottomRight = new Vector2(rect.width / 2, -rect.height / 2);
            _edgeBottomLeft = new Vector2(-rect.width / 2, -rect.height / 2);

            _maskStartPoint = _intersectionMask.localPosition;
        }

        private void UpdateBookPoint(Vector3 followLocation)
        {
            _followPoint = followLocation;

            RectTransform staticPage;
            RectTransform nonStaticPage;

            switch (_currentFlipSide)
            {
                case FlipSide.LeftToRight:
                    staticPage = _leftFlippingPage;
                    nonStaticPage = _rightFlippingPage;
                    break;

                case FlipSide.RightToLeft:
                    staticPage = _rightFlippingPage;
                    nonStaticPage = _leftFlippingPage;
                    break;

                default:
                    return;
            }

            nonStaticPage.SetParent(_intersectionMask.parent, true);
            staticPage.SetParent(_intersectionMask.parent, true);

            staticPage.localEulerAngles = Vector3.zero;

            _constrainedDragPoint = Calculate_ConstrainedDragPoint_Position(followLocation);

            if ((_currentFlipSide == FlipSide.LeftToRight && _followPoint.x < _flipRootPoint.x) || 
                (_currentFlipSide == FlipSide.RightToLeft && _followPoint.x > _flipRootPoint.x))
            {
                nonStaticPage.position = staticPage.position;
                nonStaticPage.rotation = staticPage.rotation;
                nonStaticPage.localScale = staticPage.localScale;

                _intersectionMask.localPosition = _maskStartPoint;
                _intersectionMask.rotation = Quaternion.identity;

                return;
            }

            CalculateFlipEdge(out Vector2 flipEdgeBottom, out Vector2 flipEdgeTop);
            UpdateIntersectionMask(flipEdgeBottom, flipEdgeTop);
            UpdateDynamicPage(nonStaticPage, flipEdgeBottom, flipEdgeTop);

            staticPage.SetParent(_intersectionMask, true);
            nonStaticPage.SetParent(_intersectionMask, true);
        }

        private void UpdateIntersectionMask(Vector2 flipEdgeBottom, Vector2 flipEdgeTop)
        {
            Vector2 edgeDirection = (flipEdgeTop - flipEdgeBottom).normalized;

            float angle = Mathf.Atan2(edgeDirection.y, edgeDirection.x) * Mathf.Rad2Deg;

            Quaternion targetRotation = _baseRectTransform.rotation * Quaternion.Euler(0f, 0f, angle - 90f);

            _intersectionMask.rotation = targetRotation;

            bool dragDown = _flipRootPoint.y > _constrainedDragPoint.y;

            Vector2 edgePoint = dragDown ? flipEdgeTop : flipEdgeBottom;
            Vector2 spinePoint = dragDown ? _spineTop : _spineBottom;

            float distanceToSpine = Vector2.Distance(edgePoint, spinePoint);

            Vector2 extensionDirection = dragDown ? edgeDirection : -edgeDirection;
            Vector2 targetPoint = edgePoint + extensionDirection * distanceToSpine;

            Vector3 targetPointWorld = _baseRectTransform.TransformPoint(targetPoint);

            Rect maskRect = _intersectionMask.rect;

            float maskEdgeX = _currentFlipSide switch
            {
                FlipSide.RightToLeft => maskRect.xMax,
                FlipSide.LeftToRight => maskRect.xMin,
                _ => 0f
            };

            float maskEdgeY = dragDown ? maskRect.yMax : maskRect.yMin;

            Vector3 maskEdgePoint = new Vector3(maskEdgeX, maskEdgeY, 0f);

            Vector3 currentEdgeWorld = _intersectionMask.TransformPoint(maskEdgePoint);

            _intersectionMask.position += targetPointWorld - currentEdgeWorld;
        }

        private void UpdateDynamicPage(RectTransform dynamicPage, Vector2 flipEdgeBottom, Vector2 flipEdgeTop)
        {
            RectTransform staticPage = _currentFlipSide switch
            {
                FlipSide.LeftToRight => _leftFlippingPage,
                FlipSide.RightToLeft => _rightFlippingPage,
                _ => null
            };

            if (staticPage == null)
                return;

            Vector2 edgeDirection = flipEdgeTop - flipEdgeBottom;

            if (edgeDirection.sqrMagnitude <= 0f)
                return;

            edgeDirection.Normalize();

            Vector2 staticPivot = _baseRectTransform.InverseTransformPoint(staticPage.position);

            Vector2 projection = flipEdgeBottom + Vector2.Dot(staticPivot - flipEdgeBottom, edgeDirection) * edgeDirection;

            Vector2 reflectedPivot = projection * 2f - staticPivot;

            dynamicPage.position = _baseRectTransform.TransformPoint(reflectedPivot);

            float edgeAngle = Mathf.Atan2(edgeDirection.y, edgeDirection.x) * Mathf.Rad2Deg;

            float staticAngle = (Quaternion.Inverse(_baseRectTransform.rotation) * staticPage.rotation).eulerAngles.z;

            float reflectedAngle = 2f * edgeAngle - staticAngle + 180f;

            dynamicPage.rotation = _baseRectTransform.rotation * Quaternion.Euler(0f, 0f, reflectedAngle);

            dynamicPage.localScale = staticPage.localScale;
        }

        private Vector3 Calculate_ConstrainedDragPoint_Position(Vector3 followLocation)
        {
            Vector2 target = followLocation;
            Vector2 bottom = _spineBottom;
            Vector2 top = _spineTop;
            Vector2 root = _flipRootPoint;

            if (IsInsideCircle(target, bottom, _radius1) && IsInsideCircle(target, top, _radius2))
                return followLocation;

            Vector2 bestPoint = root;
            float bestDistance = (target - root).sqrMagnitude;

            Vector2 direction1 = target - bottom;

            if (direction1.sqrMagnitude > 0f)
            {
                Vector2 candidate = bottom + direction1.normalized * _radius1;

                if (IsInsideCircle(candidate, top, _radius2))
                {
                    float distance = (candidate - target).sqrMagnitude;

                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestPoint = candidate;
                    }
                }
            }

            Vector2 direction2 = target - top;

            if (direction2.sqrMagnitude > 0f)
            {
                Vector2 candidate = top + direction2.normalized * _radius2;

                if (IsInsideCircle(candidate, bottom, _radius1))
                {
                    float distance = (candidate - target).sqrMagnitude;

                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestPoint = candidate;
                    }
                }
            }

            Vector2 centersDirection = top - bottom;
            float centersDistance = centersDirection.magnitude;

            if (centersDistance > 0f)
            {
                float a = (_radius1 * _radius1 - _radius2 * _radius2 + centersDistance * centersDistance) / (2f * centersDistance);

                float hSquared = _radius1 * _radius1 - a * a;

                if (hSquared >= 0f)
                {
                    float h = Mathf.Sqrt(hSquared);

                    Vector2 direction = centersDirection / centersDistance;
                    Vector2 midpoint = bottom + direction * a;
                    Vector2 perpendicular = new Vector2(-direction.y, direction.x);

                    Vector2 intersection1 = midpoint + perpendicular * h;
                    Vector2 intersection2 = midpoint - perpendicular * h;

                    float distance1 = (intersection1 - target).sqrMagnitude;

                    if (distance1 < bestDistance)
                    {
                        bestDistance = distance1;
                        bestPoint = intersection1;
                    }

                    float distance2 = (intersection2 - target).sqrMagnitude;

                    if (distance2 < bestDistance)
                        bestPoint = intersection2;
                }
            }

            return new Vector3(bestPoint.x, bestPoint.y, followLocation.z);
        }

        private bool IsInsideCircle(Vector2 point, Vector2 center, float radius)
        {
            return (point - center).sqrMagnitude <= radius * radius;
        }

        private void SetPageSpread(int index)
        {
            foreach (Transform child in _leftBase)
                child.SetParent(_pagesContainer);

            foreach (Transform child in _rightBase)
                child.SetParent(_pagesContainer);

            foreach (Transform child in _rightFlippingPage)
                child.SetParent(_pagesContainer);

            foreach (Transform child in _leftFlippingPage)
                child.SetParent(_pagesContainer);

            if (_pageSpreads[index] != null)
            {
                if (_pageSpreads[index].Left != null)
                    Expand(_leftBase, _pageSpreads[index].Left);

                if (_pageSpreads[index].Right != null)
                    Expand(_rightBase, _pageSpreads[index].Right);
            }
        }

        private Vector2 GetCurrentDragRootPoint(FlipSide flipSide)
        {
            if (Pointer.current == null)
                return Vector2.zero;

            Vector3 localPoint = TransformPoint(Pointer.current.position.ReadValue());

            localPoint.x = flipSide == FlipSide.LeftToRight ? _baseRectTransform.rect.xMin : _baseRectTransform.rect.xMax;

            return localPoint;
        }

        private Vector3 TransformPoint(Vector3 mouseScreenPos)
        {
            switch (_canvas.renderMode)
            {
                case RenderMode.ScreenSpaceOverlay:
                case RenderMode.ScreenSpaceCamera:
                    {
                        Camera camera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

                        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_baseRectTransform, mouseScreenPos, camera, out Vector2 localPoint))
                            return Vector3.zero;

                        return localPoint;
                    }

                case RenderMode.WorldSpace:
                    {
                        Camera camera = _canvas.worldCamera;

                        if (camera == null)
                            return Vector3.zero;

                        Ray ray = camera.ScreenPointToRay(mouseScreenPos);

                        Plane bookPlane = new Plane(
                            _baseRectTransform.TransformPoint(_edgeBottomRight),
                            _baseRectTransform.TransformPoint(_edgeBottomLeft),
                            _baseRectTransform.TransformPoint(_spineTop)
                        );

                        if (!bookPlane.Raycast(ray, out float distance))
                            return Vector3.zero;

                        Vector3 worldPoint = ray.GetPoint(distance);

                        return _baseRectTransform.InverseTransformPoint(worldPoint);
                    }

                default:
                    return Vector3.zero;
            }
        }

        private void CalculateFlipEdge(out Vector2 bottom, out Vector2 top)
        {
            Vector2 middle = (_flipRootPoint + _constrainedDragPoint) * 0.5f;

            Vector2 direction = _constrainedDragPoint - _flipRootPoint;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x);

            if (Mathf.Abs(perpendicular.y) < 0.0001f)
            {
                bottom = Vector2.zero;
                top = Vector2.zero;
                return;
            }

            float tBottom = (_baseRectTransform.rect.yMin - middle.y) / perpendicular.y;
            float tTop = (_baseRectTransform.rect.yMax - middle.y) / perpendicular.y;

            bottom = middle + perpendicular * tBottom;
            top = middle + perpendicular * tTop;
        }
    }

    [Serializable]
    public class PageSpread
    {
        [SerializeField] private RectTransform _left;
        public RectTransform Left => _left;

        [SerializeField] private RectTransform _right;
        public RectTransform Right => _right;
    }

    public enum FlipSide
    {
        None,
        LeftToRight,
        RightToLeft
    }
}
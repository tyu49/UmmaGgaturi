using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Latte_Lover.LHS_PackageImport._03._Scripts
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerTest : MonoBehaviour
    {
        [SerializeField]private float _speed;
        
        
        [Header("AfterImageSetting")] 
        [SerializeField] private float _interval = 0.4f;
        [SerializeField] private float _afterImageLifeTime = 1.3f;
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private float _alpha = 0.3f;


        [SerializeField] private EffectPlayer _m1Prefab;
        

        
        private Rigidbody2D _rb;
        private Vector2 _moveDir;
        private SpriteRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _rb = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            if (_moveDir!=Vector2.zero)
            {
                EffectManager.instance.StartAfterImage(_renderer,_interval,_afterImageLifeTime,_color,_alpha);
            }

            if (_moveDir == Vector2.zero)
            {
                EffectManager.instance.StopAfterImage(_renderer);
            }

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                EffectPoolManager.Instance.Play(_m1Prefab, transform.position);
            }
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _moveDir * _speed;
        }

        private void OnMove(InputValue value)
        {
            _moveDir = value.Get<Vector2>();
        }
    }
}
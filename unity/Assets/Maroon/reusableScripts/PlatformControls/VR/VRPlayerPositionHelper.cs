
using GameLabGraz.VRInteraction;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VRPlayerPositionHelper : MonoBehaviour
{

    private VRPlayer _player = null;
    private void Awake()
    {
        _player = GetComponent<VRPlayer>();
        Debug.Assert(_player != null);
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnNewSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnNewSceneLoaded;
    }

    void OnNewSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene != gameObject.scene) RepositionPlayer();
    }

    public void RepositionPlayer()
    {
        if (!_player || !_player.trackingOriginTransform || !_player.hmdTransform) return;
        //1. find all player objects in the scene
        var players = GameObject.FindGameObjectsWithTag("Player");

        var playerFeetOffset = _player.trackingOriginTransform.position - _player.feetPositionGuess;

        //2. deactivate all other player except me
        foreach (var player in players)
        {
            if (player != gameObject)
            {
                player.SetActive(false);
                var position = player.transform.position;
                //var rotation = player.transform.rotation;
                
                //_player.trackingOriginTransform.rotation = rotation;
                _player.trackingOriginTransform.position = position + playerFeetOffset;

                var left = _player.leftHand;
                var right = _player.rightHand;
                if (left && left.currentAttachedObjectInfo.HasValue)
                    left.ResetAttachedTransform(left.currentAttachedObjectInfo.Value);
                if (right && right.currentAttachedObjectInfo.HasValue)
                    right.ResetAttachedTransform(right.currentAttachedObjectInfo.Value);
            }
        }
    }
}

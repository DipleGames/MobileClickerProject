using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>로컬 번들의 참조 한 건을 소유하고, 교체나 씬 종료 시 한 번만 반환한다.</summary>
public sealed class AddressableAssetProvider : IAssetProvider
{
    /// <summary>로컬 카탈로그 키로 비동기 로드를 시작하고 요청 소유권을 호출자에게 넘긴다.</summary>
    public IAssetHandle<T> Load<T>(string key) where T : UnityEngine.Object
    {
        return new AssetHandle<T>(key);
    }

    private sealed class AssetHandle<T> : IAssetHandle<T> where T : UnityEngine.Object
    {
        private AsyncOperationHandle<T> _operation; // 완료 전에도 반환할 수 있는 단일 Addressables 참조다.

        public string Key { get; }
        public bool IsReady => _operation.IsValid() && _operation.Status == AsyncOperationStatus.Succeeded;
        public bool HasFailed => !_operation.IsValid() || _operation.Status == AsyncOperationStatus.Failed;

        /// <summary>같은 키를 다시 사용하는 구간에서도 각 요청의 참조를 독립적으로 보유한다.</summary>
        public AssetHandle(string key)
        {
            Key = key;
            _operation = Addressables.LoadAssetAsync<T>(key);
        }

        /// <summary>즉시 교체가 필요한 로컬 리소스만 완료를 기다리고 실패한 키와 원인을 전달한다.</summary>
        public T GetAsset()
        {
            if (!_operation.IsValid())
            {
                throw new ObjectDisposedException(Key);
            }
            T asset = _operation.IsDone ? _operation.Result : _operation.WaitForCompletion();
            if (asset == null || !IsReady)
            {
                throw new InvalidOperationException($"로컬 에셋을 읽을 수 없습니다. {Key}", _operation.OperationException);
            }
            return asset;
        }

        /// <summary>취소된 선행 요청도 반환하고 같은 핸들의 중복 해제를 방지한다.</summary>
        public void Dispose()
        {
            if (_operation.IsValid())
            {
                Addressables.Release(_operation);
                _operation = default;
            }
        }
    }
}

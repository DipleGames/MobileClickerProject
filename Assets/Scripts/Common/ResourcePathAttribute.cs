using System;
using UnityEngine;

/// <summary>리소스 경로를 인스펙터에서 지정한 형식의 에셋으로 선택한다.</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class ResourcePathAttribute : PropertyAttribute
{
    public Type AssetType { get; }

    /// <summary>경로에 등록할 수 있는 에셋 형식을 제한한다.</summary>
    public ResourcePathAttribute(Type assetType)
    {
        AssetType = assetType;
    }
}

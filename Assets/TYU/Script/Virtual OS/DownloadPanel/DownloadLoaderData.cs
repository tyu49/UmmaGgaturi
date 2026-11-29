using System;
using UnityEngine;

[Serializable]
public class DownloadLoaderData
{
    [field:SerializeField]public bool IsUsing {get;private set;}
    [field:SerializeField]public string DownLoadName{get;private set;}
    [field:SerializeField]public string DownLoadFile{get;private set;}
    [field:SerializeField]public float DownLoadTime{get;private set;}
}

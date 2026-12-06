using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
public class StallHandler : MonoBehaviour
{
    [SerializeField] int offset;
    [SerializeField] int count;
    [SerializeField]List<StallInteraction> m_StallInteractions = new List<StallInteraction>();
    [SerializeField] List<Material> m_PanelMaterials = new List<Material>();
    IEnumerator Start()
    {
        yield return new WaitUntil(() => GameManager.s_Instance.GetDataLoaded());
        List<Stall> stalls = GameManager.s_Instance.GetStalls();
        int l_count = (offset+count) <= stalls.Count ? count + offset : 0;

        for(int i = offset; i < l_count; i++)
        {
            if(!stalls[i].m_StallData.IsActive)
            {
                m_StallInteractions[i - offset].DisableStall();
            }
            //yield return LoadImage(m_PanelMaterials[i-offset],stalls[i].m_StallData.m_LogoRectangle);
            
        }
    }

    IEnumerator LoadImage(Material mat,string url)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                mat.mainTexture = texture;
            }
            else
            {
                Debug.LogError($"Failed to load image from {url}: {request.error}");
            }
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
public class LogoutHandler : MonoBehaviour
{
    public void Logout()
    {
        VirtualEventSession.Logout();
        SceneManager.LoadSceneAsync(0);
    }
}

using UnityEngine;

public class ExitManager : MonoBehaviour
{
    // Публичная функция — её нужно выбрать в событии OnClick кнопки
    public void QuitGame()
    {
        // Сохраните данные перед выходом (опционально)
        // PlayerPrefs.SetInt("SaveGame", 1);

        // Закрывает приложение (работает в собранной сборке)
        Application.Quit();
    }
}

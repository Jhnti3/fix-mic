# Fix Mic

O Fix Mic mantém o volume de entrada do microfone padrão do Windows em **100%**. Ao trocar o microfone padrão, o programa passa a acompanhar o novo dispositivo.


## Download

Baixe o executável na [versão mais recente](https://github.com/Jhnti3/fix-mic/releases/latest) e abra-o no Windows 11. O aplicativo usa o .NET Framework incluído no Windows.

## Como funciona

| | Fix Mic |
| --- | --- |
| **Como mantém o volume** | Consulta o nível pela API de áudio do Windows aproximadamente a cada 125 ms e só aplica 100% quando o nível está abaixo desse valor. |
| **Como usar** | Abra a janela para ativar o bloqueio em 100%. Você pode pausar e reativar o bloqueio pela janela ou pela bandeja do Windows. |
| **Depois de reiniciar** | Marque **Iniciar ao entrar no Windows** para que o Agendador de Tarefas inicie o Fix Mic em segundo plano a cada login. |
| **Arquivos para executar** | Basta baixar o executável. |

O **X** recolhe a janela para a bandeja. Use **Sair**, na janela ou na bandeja, para encerrar o programa e liberar o ajuste do volume.

O programa usa o nível de entrada do dispositivo de gravação padrão do Windows. Ajustes internos de ganho de um aplicativo ou do próprio microfone são independentes desse nível.

## Compilar

O projeto usa C# e Windows Forms do .NET Framework já presente no Windows 11. Encerre o Fix Mic pelo menu **Sair** e execute `build.ps1` no PowerShell para recompilar nesta pasta.

<img width="391" height="359" alt="image" src="https://github.com/user-attachments/assets/9957b264-e601-457c-8fb5-a8e170101e3b" />


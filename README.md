# Point Vert

**English** | [Français](#français)

A small dot next to the Windows clock that tells you whether your PC is idle or busy. *Point Vert* is French for "green dot".

- 🟢 **Green**: the PC is idle.
- 🟠 **Orange**: the PC is busy.

Hover over the dot to see processor activity, disk activity and the most active program.

Free, with no ads. The program does not connect to the Internet and does not collect anything. Its menus and messages are in French.

## Installation

Requires 64-bit Windows 10 or 11.

1. Download `Installer-Point-Vert.zip` from the [**Releases**](https://github.com/twiipi/point-vert/releases/latest) page, then extract it.
2. Double-click `Installer Point Vert.exe`. Administrator rights are not needed.
3. If the dot does not appear next to the clock, click the small `^` arrow and drag the dot next to the clock.

Point Vert then starts with Windows. The installer deletes itself once the installation is complete.

### Is Windows blocking the file?

The program is not signed, because certificates cost money. Windows may therefore show a warning, and **Smart App Control** may block it completely. The full source code is available here, so anyone can read it and compile it.

## Usage

Right-click the dot to:

- choose whether it starts with Windows (*Lancer au démarrage de Windows*);
- uninstall it (*Désinstaller*);
- quit (*Quitter*).

## How it works

Activity is measured every 2 seconds.

| Color | Condition |
|---|---|
| Orange | Processor at 20% or more, or disk at 30% or more, for 5 seconds |
| Green | Below both thresholds for 15 seconds |

You can change these values at the top of the `Etat` class in `PointVert.cs`.

The program is copied to `%LOCALAPPDATA%\PointVert`. Automatic startup uses a single registry value, `PointVert`, in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Uninstalling removes both.

## Building

Everything is in a single file, `PointVert.cs`. The compiler included with Windows is enough. In the Command Prompt, from the project folder:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /codepage:65001 /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:"Installer Point Vert.exe" PointVert.cs
```

## License

[MIT](LICENSE): free to use, modify and share.

---

## Français

[English](#point-vert) | **Français**

Un petit point près de l'horloge de Windows, qui dit si le PC est calme ou s'il travaille.

- 🟢 **Vert** : le PC est calme.
- 🟠 **Orange** : le PC travaille.

En passant la souris dessus, on voit l'activité du processeur, celle du disque et le programme le plus actif.

Gratuit, sans publicité. Le programme ne se connecte pas à Internet et ne collecte rien.

### Installation

Il faut Windows 10 ou 11 en 64 bits.

1. Télécharger `Installer-Point-Vert.zip` dans la page [**Releases**](https://github.com/twiipi/point-vert/releases/latest), puis l'extraire.
2. Double-cliquer sur `Installer Point Vert.exe`. Les droits d'administrateur ne sont pas nécessaires.
3. Si le point n'apparaît pas à côté de l'horloge, cliquer sur la petite flèche `^` et le faire glisser vers l'horloge.

Point Vert se lance ensuite avec Windows. L'installateur s'efface tout seul une fois l'installation terminée.

#### Windows bloque le fichier ?

Le programme n'est pas signé (un certificat est payant). Windows peut donc afficher un avertissement, et le **Contrôle intelligent des applications** peut le bloquer complètement. Le code source est ici en entier : chacun peut le lire et le compiler.

### Utilisation

Un clic droit sur le point permet de :

- choisir s'il se lance au démarrage de Windows ;
- le désinstaller ;
- le quitter.

### Fonctionnement

La mesure se fait toutes les 2 secondes.

| Couleur | Condition |
|---|---|
| Orange | Processeur à 20 % ou plus, ou disque à 30 % ou plus, pendant 5 secondes |
| Vert | En dessous de ces deux seuils pendant 15 secondes |

Ces valeurs se changent au début de la classe `Etat`, dans `PointVert.cs`.

Le programme est copié dans `%LOCALAPPDATA%\PointVert`. Le démarrage automatique utilise une seule valeur du registre, `PointVert`, dans `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. La désinstallation supprime les deux.

### Compiler

Tout est dans un seul fichier, `PointVert.cs`. Le compilateur fourni avec Windows suffit. Dans l'invite de commandes, depuis le dossier du projet :

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /codepage:65001 /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:"Installer Point Vert.exe" PointVert.cs
```

### Licence

[MIT](LICENSE) : utilisation, modification et partage libres.

# Point Vert

Un petit point près de l'horloge de Windows, qui dit si le PC est calme ou s'il travaille.

- 🟢 **Vert** : le PC est calme.
- 🟠 **Orange** : le PC travaille.

En passant la souris dessus, on voit l'activité du processeur, celle du disque et le programme le plus actif.

Gratuit, sans publicité. Le programme ne se connecte pas à Internet et ne collecte rien.

## Installation

Il faut Windows 10 ou 11 en 64 bits.

1. Télécharger `Installer-Point-Vert.zip` dans la page **Releases**, puis l'extraire.
2. Double-cliquer sur `Installer Point Vert.exe`. Les droits d'administrateur ne sont pas nécessaires.
3. Si le point n'apparaît pas à côté de l'horloge, cliquer sur la petite flèche `^` et le faire glisser vers l'horloge.

Point Vert se lance ensuite avec Windows. L'installateur s'efface tout seul une fois l'installation terminée.

### Windows bloque le fichier ?

Le programme n'est pas signé (un certificat est payant). Windows peut donc afficher un avertissement, et le **Contrôle intelligent des applications** peut le bloquer complètement. Le code source est ici en entier : chacun peut le lire et le compiler.

## Utilisation

Un clic droit sur le point permet de :

- choisir s'il se lance au démarrage de Windows ;
- le désinstaller ;
- le quitter.

## Fonctionnement

La mesure se fait toutes les 2 secondes.

| Couleur | Condition |
|---|---|
| Orange | Processeur à 20 % ou plus, ou disque à 30 % ou plus, pendant 5 secondes |
| Vert | En dessous de ces deux seuils pendant 15 secondes |

Ces valeurs se changent au début de la classe `Etat`, dans `PointVert.cs`.

Le programme est copié dans `%LOCALAPPDATA%\PointVert`. Le démarrage automatique utilise une seule valeur du registre, `PointVert`, dans `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. La désinstallation supprime les deux.

## Compiler

Tout est dans un seul fichier, `PointVert.cs`. Le compilateur fourni avec Windows suffit. Dans l'invite de commandes, depuis le dossier du projet :

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /codepage:65001 /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:"Installer Point Vert.exe" PointVert.cs
```

## Licence

[MIT](LICENSE) : utilisation, modification et partage libres.

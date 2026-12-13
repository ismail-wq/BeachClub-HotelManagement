# Beach Club — application de gestion hôtelière

Cette archive conserve l'architecture et les fonctionnalités existantes du projet :

- `Hotel.Web` : Front-office ASP.NET Core MVC (clients) et pages d'administration Web.
- `Hotel.BackOffice` : application desktop WPF pour les opérations de l'équipe.
- `Hotel.Domain` : entités et énumérations métier.
- `Hotel.Infrastructure` : Entity Framework Core, SQL Server, services de réservation, emails, documents PDF/QR et exports.
- `Hotel.Tests` et `Hotel.Tests.Integration` : tests automatisés existants.

## Démarrage (Windows, .NET 8)

1. Installer le SDK .NET 8 et SQL Server LocalDB.
2. Ouvrir `HotelManagement.sln` dans Visual Studio 2022 ou un IDE compatible.
3. Vérifier la chaîne `DefaultConnection` dans `Hotel.Web/appsettings.json` et `Hotel.BackOffice/appsettings.json`.
4. Démarrer le site client :

   ```powershell
   dotnet run --project Hotel.Web
   ```

   Le profil de lancement fourni utilise `https://localhost:7150` et `http://localhost:5150`.

5. Démarrer le Back-office WPF sur Windows :

   ```powershell
   dotnet run --project Hotel.BackOffice
   ```

6. Lancer les tests :

   ```powershell
   dotnet test Hotel.Tests/Hotel.Tests.csproj
   dotnet test Hotel.Tests.Integration/Hotel.Tests.Integration.csproj
   ```

## Comptes et configuration

Les valeurs de démonstration et le code d'accès WPF présents dans les fichiers `appsettings*.json` proviennent de l'archive initiale. Changez ces valeurs avant toute utilisation réelle ou mise en production. Ne publiez jamais de mot de passe SMTP, secret, mot de passe administrateur ou code d'accès dans Git.

L'envoi d'emails est désactivé par défaut (`Email:Enabled=false`). Configurez votre serveur SMTP via User Secrets ou variables d'environnement, puis activez l'envoi uniquement lorsque les paramètres sont exacts.

## Modifications de cette version

- Identité visuelle « Beach Club » en français, avec une palette bleu océan, fond clair, cartes arrondies et navigation modernisée.
- Page d'accueil avec recherche (dates, capacité et budget) et raccourcis vers le catalogue.
- Catalogue de chambres avec filtres de capacité, budget, dates, tri et pagination existante conservée ; le nombre de voyageurs choisi est transmis au formulaire de réservation dans la limite de la capacité de la chambre.
- Vérification cohérente des dates de recherche : une arrivée doit être ultérieure à aujourd'hui et le départ après l'arrivée.
- Formulaires d'inscription, de connexion et de réservation restylés et adaptés aux écrans mobiles.
- Espace client : profil et historique de réservation plus lisibles, statuts présentés en français.
- Administration Web : indicateurs et accès rapides réorganisés, tableaux de réservations et de chambres modernisés.
- Back-office WPF : nouvelle barre latérale, en-tête, styles de formulaires et de tableaux, libellés de statuts en français.
- PDF de réservation et nom d'expéditeur email brandés « Beach Club ».
- Image SVG locale de secours pour les chambres quand une photo n'est pas accessible.

## Notes de validation et de déploiement

- Les dépendances Bootstrap et Bootstrap Icons ainsi que les photos de la bannière sont chargées depuis des CDN / URLs externes ; une connexion Internet est nécessaire pour ces ressources. Les composants et la mise en page restent utilisables sans photo de bannière.
- L'archive initiale ne contenait pas de migration EF Core dans `Hotel.Infrastructure/Data/Migrations`. Le projet comporte une initialisation `EnsureCreated` réservée au développement et exige des migrations pour un environnement hors développement. Générer et tester une migration avant un déploiement de production.
- Vérifier les URL, les données d'hôtel, les tarifs, les conditions d'annulation, les modèles d'emails et les paramètres régionaux avant un usage réel.
- La compilation et l'exécution .NET doivent être vérifiées sur une machine Windows disposant du SDK .NET 8, de SQL Server LocalDB et des charges de travail WPF. L'environnement ayant servi à préparer cette archive ne disposait pas de `dotnet`, donc aucun résultat de compilation ne peut être affirmé ici.

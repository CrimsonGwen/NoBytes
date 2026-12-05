Accountcontroller:
1. Kan Account aanmaken --> Happy path = klant is succesvol aangemaakt en navigatie is succesvol
	1. Systeemfout --> unhappy path = systeem toont een foutmelding en behoudt de ingevoerde data
	2. Verplichte velden --> unhappy path = systeem toont validatie fouten bij verkeerd invullen van verplichte velden
	3. Emailadres bestaat al --> unhappy path = als email adres al bestaat toont het systeem een foutmelding en keer terug naar registratieformulier

2. Manage account --> Happy path = klantwijziging wordt doorgevoerd & verwijderde gebruiker kan niet meer inloggen
	1. Verwijderde gebruiker probeerd in te loggen --> unhappy path = systeem toont foutmelding en keert terug naar inlogscherm

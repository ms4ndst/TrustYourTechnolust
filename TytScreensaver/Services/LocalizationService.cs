using TytScreensaver.Models;

namespace TytScreensaver.Services;

/// <summary>
/// Provides UI string translations for the configuration form.
/// Add new languages by extending the <see cref="AppLanguage"/> enum and
/// adding a corresponding entry in <see cref="_strings"/>.
/// </summary>
public sealed class LocalizationService
{
    public record UiStrings(
        string WindowTitle,
        string Tagline,
        string FixedTextNote,
        string ButtonFont,
        string ButtonTextColor,
        string ButtonBgColor,
        string LabelAnimation,
        string LabelSpeed,
        string LabelLanguage,
        string ButtonTest,
        string ButtonSave,
        string ButtonCancel,
        string TooltipFont,
        string TooltipTextColor,
        string TooltipBgColor,
        string TooltipAnimation,
        string TooltipSpeed
    );

    private static readonly Dictionary<AppLanguage, UiStrings> _strings = new()
    {
        [AppLanguage.English] = new(
            WindowTitle:    "TRUST YOUR TECHNOLUST — Screensaver Settings",
            Tagline:        "TRUST YOUR TECHNOLUST",
            FixedTextNote:  "Customize how your screensaver looks and moves.",
            ButtonFont:     "Font",
            ButtonTextColor: "Text Color",
            ButtonBgColor:  "Background",
            LabelAnimation: "Animation",
            LabelSpeed:     "Speed",
            LabelLanguage:  "Language",
            ButtonTest:     "▶  Preview",
            ButtonSave:     "Save",
            ButtonCancel:   "Cancel",
            TooltipFont:    "Choose font family, size and style",
            TooltipTextColor: "Pick the text colour",
            TooltipBgColor: "Pick the background colour",
            TooltipAnimation: "Select animation style",
            TooltipSpeed:   "Adjust animation speed (1 = slow, 20 = fast)"
        ),
        [AppLanguage.Swedish] = new(
            WindowTitle:    "TRUST YOUR TECHNOLUST — Skärmsläckarinställningar",
            Tagline:        "TRUST YOUR TECHNOLUST",
            FixedTextNote:  "Anpassa hur din skärmsläckare ser ut och rör sig.",
            ButtonFont:     "Teckensnitt",
            ButtonTextColor: "Textfärg",
            ButtonBgColor:  "Bakgrund",
            LabelAnimation: "Animation",
            LabelSpeed:     "Hastighet",
            LabelLanguage:  "Språk",
            ButtonTest:     "▶  Förhandsgranska",
            ButtonSave:     "Spara",
            ButtonCancel:   "Avbryt",
            TooltipFont:    "Välj teckensnittsfamilj, storlek och stil",
            TooltipTextColor: "Välj textfärg",
            TooltipBgColor: "Välj bakgrundsfärg",
            TooltipAnimation: "Välj animationsstil",
            TooltipSpeed:   "Justera animationshastighet (1 = långsam, 20 = snabb)"
        ),
        [AppLanguage.German] = new(
            WindowTitle:    "TRUST YOUR TECHNOLUST — Bildschirmschoner-Einstellungen",
            Tagline:        "TRUST YOUR TECHNOLUST",
            FixedTextNote:  "Passe das Aussehen und die Bewegung deines Bildschirmschoners an.",
            ButtonFont:     "Schriftart",
            ButtonTextColor: "Textfarbe",
            ButtonBgColor:  "Hintergrund",
            LabelAnimation: "Animation",
            LabelSpeed:     "Geschwindigkeit",
            LabelLanguage:  "Sprache",
            ButtonTest:     "▶  Vorschau",
            ButtonSave:     "Speichern",
            ButtonCancel:   "Abbrechen",
            TooltipFont:    "Schriftfamilie, Größe und Stil wählen",
            TooltipTextColor: "Textfarbe auswählen",
            TooltipBgColor: "Hintergrundfarbe auswählen",
            TooltipAnimation: "Animationsstil wählen",
            TooltipSpeed:   "Animationsgeschwindigkeit anpassen (1 = langsam, 20 = schnell)"
        ),
        [AppLanguage.French] = new(
            WindowTitle:    "TRUST YOUR TECHNOLUST — Paramètres de l'économiseur d'écran",
            Tagline:        "TRUST YOUR TECHNOLUST",
            FixedTextNote:  "Personnalisez l'apparence et le mouvement de votre économiseur d'écran.",
            ButtonFont:     "Police",
            ButtonTextColor: "Couleur du texte",
            ButtonBgColor:  "Arrière-plan",
            LabelAnimation: "Animation",
            LabelSpeed:     "Vitesse",
            LabelLanguage:  "Langue",
            ButtonTest:     "▶  Aperçu",
            ButtonSave:     "Enregistrer",
            ButtonCancel:   "Annuler",
            TooltipFont:    "Choisir la police, la taille et le style",
            TooltipTextColor: "Choisir la couleur du texte",
            TooltipBgColor: "Choisir la couleur de l'arrière-plan",
            TooltipAnimation: "Choisir le style d'animation",
            TooltipSpeed:   "Ajuster la vitesse d'animation (1 = lent, 20 = rapide)"
        ),
        [AppLanguage.Spanish] = new(
            WindowTitle:    "TRUST YOUR TECHNOLUST — Configuración del protector de pantalla",
            Tagline:        "TRUST YOUR TECHNOLUST",
            FixedTextNote:  "Personaliza el aspecto y movimiento de tu protector de pantalla.",
            ButtonFont:     "Fuente",
            ButtonTextColor: "Color de texto",
            ButtonBgColor:  "Fondo",
            LabelAnimation: "Animación",
            LabelSpeed:     "Velocidad",
            LabelLanguage:  "Idioma",
            ButtonTest:     "▶  Vista previa",
            ButtonSave:     "Guardar",
            ButtonCancel:   "Cancelar",
            TooltipFont:    "Elegir familia, tamaño y estilo de fuente",
            TooltipTextColor: "Seleccionar el color del texto",
            TooltipBgColor: "Seleccionar el color de fondo",
            TooltipAnimation: "Seleccionar el estilo de animación",
            TooltipSpeed:   "Ajustar la velocidad de animación (1 = lento, 20 = rápido)"
        ),
    };

    public UiStrings Get(AppLanguage language) =>
        _strings.TryGetValue(language, out var strings) ? strings : _strings[AppLanguage.English];
}

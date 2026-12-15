import { Link } from 'react-router-dom'

export default function DataNotice({ signedIn }) {
  return (
    <article className="panel privacy-policy">
      <h1>Privatumo politika</h1>
      <p>Šis aprašas taikomas vietinei mokomajai „Gamify“ versijai.
        Dėl duomenų tvarkymo kreipkitės į šią kopiją prižiūrintį administratorių.</p>
      <h2>Kokius duomenis naudojame?</h2>
      <p>Paskyrai sukurti reikia vardo, el. pašto ir slaptažodžio. Saugome slaptažodžio maišą.
        Prisijungimo sesija galioja iki 8 valandų. Žaidimams atrinkti naudojame jūsų nurodytą gimimo
        datą, platformas, kompiuterio galimybes, biudžetą, patirtį ir paieškos kriterijus.</p>
      <p>Saugome paieškų istoriją, grojaraščius, narystes grupėse, vertinimus, komentarus ir
        parduotuvių nuorodų paspaudimus. Žemai įvertintus žaidimus asmeninėje paieškoje rodome
        vėliau, o PSN rekomendacijose jų nesiūlome.</p>
      <h2>Kas gali matyti informaciją?</h2>
      <p>Grupių kūrėjai gali rasti naudotojus pagal vardą ar el. paštą ir matyti šiuos duomenis.
        Administratoriai mato paskyrų sąrašą, vertinimus ir komentarus. Visi, turintys bendrinimo
        nuorodą, gali matyti grojaraščio pavadinimą ir žaidimus, kol nuorodą atšauksite.
        Į viešus pavadinimus ir komentarus nerašykite jautrios informacijos.</p>
      <h2>Kada duomenys siunčiami kitoms paslaugoms?</h2>
      <p>Įprastai paieškai „OpenAI“ gauna užklausos tekstą ir atrankos kriterijus, įskaitant
        amžiaus reitingų ribas. Įvedus PSN slapyvardį, „PS Playtime“ gauna jį viešai žaidimų
        istorijai rasti. Rezultatus laikinai saugome 5 minutes. PSN rekomendacijas skaičiuoja
        vietinis „Qwen“ per „Ollama“.</p>
      <p>Parduotuvių ir viršelių teikėjai gauna užklausas, kai tikriname kainas, naršyklė
        įkelia vaizdus arba atveriate nuorodą. Šios paslaugos duomenis tvarko pagal savo taisykles.</p>
      <h2>Kaip valdyti savo duomenis?</h2>
      <p>Profilyje galite taisyti duomenis, atsisiųsti JSON kopiją ir slaptažodžiu patvirtinti
        paskyros ištrynimą. Atskirai galite šalinti istorijos įrašus ir grojaraščius.
        Kitus paskyros duomenis saugome iki paskyros ištrynimo.</p>
      <p>Ištrynus paskyrą pašalinami jos įrašai iš veikiančios duomenų bazės ir užbaigiamos sesijos.
        Bendri užklausų skaičiai ir trukmės saugomi be naudotojų identifikatorių maždaug 7 dienas.
        Ištrynimas nepašalina anksčiau atsisiųstų failų, atskirų atsarginių kopijų ar kitų paslaugų įrašų.</p>
      <p>Dėl kitų prašymų kreipkitės į administratorių. Skundą galite pateikti
        {' '}<a href="https://vdai.lrv.lt/" target="_blank" rel="noopener noreferrer">Valstybinei duomenų apsaugos inspekcijai</a>.</p>
      <Link to={signedIn ? '/profile' : '/register'}>{signedIn ? 'Grįžti į profilį' : 'Grįžti į registraciją'}</Link>
    </article>
  )
}

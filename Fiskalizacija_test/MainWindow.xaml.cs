using Cis;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace Fiskalizacija
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
			FiscalizationComInterop fiskalizacija;
            RacunType racun;
            RacunOdgovor racunOdgovor;
            X509Certificate2 certificate;

            InitializeComponent();

            string Oib     = "52347609859"; // OIB od Tegre
            string OibOper = "98642375382"; // OIB od kreatorja računa
			
			string ZKI;
            string JIR;

            try
            {
                //dodati zaradi podpisovanja XML vsebine (upoablja se SHA1 podpisani XML)
                AppContext.SetSwitch("Switch.System.Security.Cryptography.Xml.UseInsecureHashAlgorithms", true);
                AppContext.SetSwitch("Switch.System.Security.Cryptography.Pkcs.UseInsecureHashAlgorithms", true);

                //1. Setavimo vsebino računa
                //-----------------------------------------------------------------------------------------------------------------
                racun = new RacunType();
                racun.BrRac = new BrojRacunaType();
                racun.BrRac.OznNapUr = "1";                                                 //oznaka naplatnog uređaja
                racun.BrRac.OznPosPr = "1";                                                 //oznaka poslovnog prostora
                racun.BrRac.BrOznRac = "3";                                                 //numerički broj računa
                racun.DatVrijeme = DateTime.Now.ToString(Fiscalization.DATE_FORMAT_LONG);   //datum i vrijene izdavanja računa
                racun.IznosUkupno = (-2.90).ToString("N2", CultureInfo.InvariantCulture);   //iznos ukupno
                racun.NacinPlac = NacinPlacanjaType.G;                                      //način plaćanja (G - gotovina, T - transakcijski račun, C - ček, K - kartica, O - ostalo)
                racun.NakDost = false;                                                      //naknadna dostava računa poreznoj upravi (račun izdan bez JIR-a)
                racun.Oib = Oib;                                                            //OIB od Tegre d.o.o.
                racun.OibOper = OibOper;                                                    //OIB osobe, koja izdaje račun
                racun.OznSlijed = OznakaSlijednostiType.N;                                  //Oznaka slijednosti brojeva računa (P - na nivou poslovnog prostora, N - na nivou uređaja za izdavanje računa)
                racun.Pdv = new[]                                                           //Porez na dodanu vrijednost
                {
                    new PorezType
                    {
                        Stopa    = (25.00).ToString("N2", CultureInfo.InvariantCulture),    //Porezna stopa
                        Osnovica = (-2.32).ToString("N2", CultureInfo.InvariantCulture),    //Osnovica
                        Iznos    = (-0.58).ToString("N2", CultureInfo.InvariantCulture),    //Iznos poreza 
                    }
                };
                racun.USustPdv = true;                                                      //U sustavu PDV (Oznaka je li obveznik u sustavu PDV-a ili nije.)
				
				//2. preberemo certifikat za podpisovanje
				//-----------------------------------------------------------------------------------------------------------------                
				//certificate = LoadCertificateFromStore(Oib);
				//certificate = LoadCertificateFromString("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", "Tegra2023");
				certificate = LoadCertificateFromString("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", "DKWSUG1F453R");

				//3. kličemo fiskalizacijo računa
				//-----------------------------------------------------------------------------------------------------------------

				//testiramo povezav na strežnik davčne uprave
				fiskalizacija = new FiscalizationComInterop();                
                if(fiskalizacija.SendEcho("Test echo", 0, true) != "Test echo")
                    throw new Exception("Komunikacija s strežnikom ni uspela.");

                //pridobimo ZKI oznako
                fiskalizacija.GenerateZki(racun, certificate);
                ZKI = racun.ZastKod;

                //fiskalizacija računa
                racunOdgovor = fiskalizacija.SendInvoice(racun, certificate, 0, true, true);

                if (racunOdgovor == null)
                    throw new Exception("Račun ni fiskaliziran.");

                if (racunOdgovor.Jir == null)
                    throw new Exception("Jir ni vrnjen.");

                //pridobimo JIR oznako
                JIR = racunOdgovor.Jir;

                MessageBox.Show("ZKI:" + ZKI + " JIR:" + JIR, "Davčno potrjen račun");

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Napaka pri fiskalizaciji!", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public X509Certificate2 LoadCertificateFromStore(string oib)
        {
            if (string.IsNullOrWhiteSpace(oib))
                throw new ArgumentException("OIB must not be empty.");

            // probamo najprej CurrentUser store
            X509Certificate2 cert = FindCertInStore(StoreLocation.CurrentUser, oib);

            if (cert != null)
                return cert;

            // če manjka, probamo še LocalMachine
            cert = FindCertInStore(StoreLocation.LocalMachine, oib);

            if (cert != null)
                return cert;

            throw new Exception($"Certificate with OIB '{oib}' not found in Certificate Store.");
        }

		private X509Certificate2 LoadCertificateFromString(string certString, string password)
		{
			// Preveri, ali je niz prazen
			if (string.IsNullOrWhiteSpace(certString))
				throw new ArgumentException("Certifikat ne sme biti prazen");

			// Preveri, ali je base64 format
			if (!IsBase64String(certString))
				throw new ArgumentException("Certifikat ni v pravilnem base64 formatu");

			try
			{
				byte[] certBytes = Convert.FromBase64String(certString);

				//poskusi ustvariti certifikat
				X509Certificate2 cert = new X509Certificate2(
					certBytes,
					password,
					X509KeyStorageFlags.MachineKeySet |
					X509KeyStorageFlags.Exportable |
					X509KeyStorageFlags.PersistKeySet
				);

				return cert;
			}
			catch (CryptographicException cex)
			{
				//javimo napako
				throw new Exception("Napaka pri branju certifikata za fiskalizacijo.", cex);
			}
		}

		private bool IsBase64String(string base64)
		{
			if (string.IsNullOrEmpty(base64) || base64.Length % 4 != 0)
				return false;

			try
			{
				Convert.FromBase64String(base64);
				return true;
			}
			catch
			{
				return false;
			}
		}

		private X509Certificate2 FindCertInStore(StoreLocation location, string oib)
        {
            using (var store = new X509Store(StoreName.My, location))
            {
                store.Open(OpenFlags.ReadOnly);

                // Iščemo po Subject Name (najbolj običajno)
                var certs = store.Certificates.Find(
                    X509FindType.FindBySubjectName,
                    oib,
                    validOnly: false
                );

                if (certs.Count > 0)
                    return certs[0];
            }

            return null;
        }
    }
}

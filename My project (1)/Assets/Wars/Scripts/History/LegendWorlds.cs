namespace Wars
{
    /// <summary>
    /// The old worlds of Face the Legends. Land is written as in Era. The borders follow today's provinces,
    /// so they are close to the real old borders but not exact, and many small peoples are put together.
    /// </summary>
    public static partial class LegendWorlds
    {
        // Lands far away from the story, almost the same in every old world.
        private static Era FarLands(this Era era, string middleAmerica, string maya, string andes, string westAfrica) => era
            .Add("USA", "North American Peoples", null, 0, 0, 0, 26, "USA CAN VIR PRI SPM GRL")
            .Add("MEX", middleAmerica, null, 0, 0, 0, 34, "MEX FRA=Clipperton_Island")
            .Add("GTM", maya, null, 0, 0, 0, 34, "GTM BLZ HND SLV MEX=Yucatán+Quintana_Roo+Campeche+Chiapas+Tabasco")
            .Add("CUB", "Taino Islands", null, 0, 0, 0, 22, "CUB HTI DOM JAM BHS ATG AIA ABW BLM BRB CUW CYM DMA GRD KNA LCA MAF MSR SXM TCA TTO VCT VGB FRA=Martinique+Guadeloupe USA=Navassa_Island NLD@-70,10,-60,20")
            .Add("COL", "Chibcha Lands", null, 0, 0, 0, 26, "COL PAN CRI NIC")
            .Add("PER", andes, null, 0, 0, 0, 36, "PER ECU BOL")
            .Add("CHL", "Mapuche Lands", null, 0, 0, 0, 26, "CHL ARG URY")
            .Add("BRA", "Peoples of the Amazon", null, 0, 0, 0, 22, "BRA VEN GUY SUR PRY FRA=French_Guiana")
            .Add("AUS", "Aboriginal Lands", null, 0, 0, 0, 20, "AUS")
            .Add("PNG", "Pacific Islands", null, 0, 0, 0, 20, "PNG SLB VUT NCL FJI TON WSM ASM KIR TUV NRU FSM PLW MHL MNP GUM COK NIU PYF WLF USA@-180,-5,-150,30 USA=Wake_Island")
            .Add("NGA", westAfrica, null, 0, 0, 0, 28, "NGA BEN TGO GHA CIV LBR SLE GIN GNB GMB SEN BFA")
            .Add("COD", "Bantu Peoples", null, 0, 0, 0, 25, "COD COG GAB GNQ CMR CAF AGO ZMB MWI RWA BDI UGA TZA KEN MOZ ZWE COM FRA=Mayotte+Réunion")
            .Add("ZAF", "San and Khoikhoi Lands", null, 0, 0, 0, 22, "ZAF NAM BWA LSO SWZ")
            .Add("SOM", "Somali Coast", null, 0, 0, 0, 30, "SOM SOL DJI")
            .Add("PHL", "Barangays of the Philippines", null, 0, 0, 0, 26, "PHL PGA");

        private const string
            Empty = "ATF:Empty Islands;HMD:Empty Islands;SGS:Empty Islands;BMU:Empty Islands;SHN:Empty Islands;IOT:Empty Islands;FLK:Empty Islands;PCN:Empty Islands;NFK:Empty Islands;" +
                "CPV:Empty Islands;STP:Empty Islands;MUS:Empty Islands;SYC:Empty Islands;NZL:Aotearoa;MDV:Maldive Islands;TWN:Formosan Peoples;FRO:Faroe Islands;ISL:Iceland;MDG:Madagascar;JEY:Channel Islands;GGY:Channel Islands",
            Islands = "IDN MYS SGP BRN TLS",
            BlackSea = "RUS=Krasnodar_Krai+Republic_of_Adygea+Rostov+Sevastopol+Autonomous_Republic_of_Crimea",
            Caucasus = "RUS=Republic_of_Dagestan+Chechen_Republic+Republic_of_Ingushetia+Kabardino-Balkaria+Karachay-Cherkess_Republic+Republic_of_North_Ossetia-Alania",
            Siberia = "RUS@60,49,190,83 RUS=Chukotka_Autonomous_Okrug+Russia+Jewish+Primorsky_Krai",
            Gaul = "FRA@-6,42,10,52",
            Iberia = "ESP PRT AND GIB",
            SouthItaly = "ITA@13.6,37.5,19,42.4",
            Sicily = "ITA@11,36,15.6,38.25",
            Sardinia = "ITA@8,38.5,10,41.3",
            TurkishThrace = "TUR=Kırklareli+Edirne+Tekirdağ",
            NorthVietnam = "VNM@102,16.9,108.6,24",
            NorthAlgeria = "DZA@5.3,34.8,9,37.5",
            WestLibya = "LBY@9,29.8,20,34",
            Cyrenaica = "LBY=Butnan+Al_Qubbah+Jabal_al_Akhdar+Marj+Benghazi",
            Berbers = "DZA@-9,18,5.3,38 DZA@5.3,18,12,34.8 MAR SAH LBY@9,20,27,29.8",
            Kashmir = "KAS IND=Jammu_and_Kashmir+Ladakh+Himachal_Pradesh PAK=Azad_Kashmir+Gilgit-Baltistan",
            Assam = "IND=Assam+Arunachal_Pradesh+Meghalaya+Nagaland+Manipur+Mizoram+Tripura";

        /// <summary>The year 633: the Rashidun Caliphate rides against the two giants, Rome and Persia.</summary>
        public static Era Of633() => new Era
            {
                Year = 633, Month = 1, Title = "The Sword of God", PeopleShare = 0.026, MoneyPerMillion = 380, Range = 3.5f, Old = true, OldNames = History.Names(Empty),
                Wars = new[] { (3, "SAU", "IRN"), (14, "SAU", "TUR") },
            }
            .FarLands("Cities of Mexico", "Maya Cities", "Wari and Moche", "West African Kingdoms")
            .Add("RUS", "Finno-Ugric Peoples", null, 1.5, 0, 0, 24, "RUS FIN ALD EST")
            .Add("SIB", "Siberian Peoples", null, 0.6, 0, 0, 22, Siberia)
            .Add("NOR", "Norse Kingdoms", "draw:h 8C2F2F E9DFC7", 1, 0, 0, 40, "NOR SWE DNK DEU=Schleswig-Holstein")
            .Add("LTU", "Baltic Tribes", null, 0.5, 0, 0, 30, "LTU LVA RUS=Kaliningrad")
            .Add("POL", "Slavic Tribes", "draw:h F3E3C3 A8452B", 3.5, 0, 0, 34, "POL BLR UKR MDA DEU=Brandenburg+Berlin+Saxony+Mecklenburg-Western_Pomerania")
            .Add("CZE", "Samo's Kingdom", "draw:h 2F6B4F F3E3C3", 0.9, 0, 0, 44, "CZE SVK SVN")
            .Add("NLD", "Saxons and Frisians", "draw:h B03A2E FFFFFF B03A2E", 0.9, 0, 0, 42, "NLD@3,50,8,54 DEU=Lower_Saxony+North_Rhine-Westphalia+Saxony-Anhalt+Free_Hanseatic_Bremen+Hamburg")
            .Add("FRA", "Frankish Kingdom", "draw:h 1F3A93;disc F2C14E .3 .66 .1;disc F2C14E .7 .66 .1;disc F2C14E .5 .3 .1", 7, 0, 45, 52, Gaul + " BEL LUX CHE LIE MCO AUT DEU=Rhineland-Palatinate+Saarland+Hesse+Baden-Württemberg+Bavaria+Thuringia")
            .Add("ESP", "Visigothic Kingdom", "draw:h B5121B F2C14E B5121B", 4.5, 0, 35, 46, Iberia + " FRA=Aude+Hérault+Pyrénées-Orientales+Gard")
            .Add("GBR", "Anglo-Saxon Kingdoms", "draw:h FFFFFF;cross B03A2E .5 .16", 0.9, 0, 0, 42, "GBR")
            .Add("SCO", "Britons and Picts", "draw:h 2B6CB0;saltire FFFFFF .1", 0.5, 0, 0, 38, "GBR@-9,50,-3.05,62 GBR@-3.5,55.3,0,62 IMN")
            .Add("IRL", "Irish Kingdoms", "draw:h 1E7A46;disc F2C14E .5 .5 .22", 0.5, 0, 0, 36, "IRL GBR@-8.5,53.9,-5.4,55.25")
            .Add("ITA", "Lombard Kingdom", "draw:h 1E7A46 FFFFFF", 3, 0, 28, 48, "ITA SMR")
            .Add("HUN", "Avar Khaganate", "draw:h 5A3A22;moon F2C14E .5 .5 .28 5A3A22", 1.6, 0, 40, 50, "HUN ROU SRB=North_Bačka+West_Bačka+North_Banat+Srem+South_Bačka+Central_Banat+South_Banat")
            .Add("SRB", "South Slavs", "draw:h FFFFFF 3B6EA8", 0.9, 0, 0, 36, "SRB@18.9,42,22.9,44.95 KOS MNE BIH HRV MKD")
            .Add("BLG", "Old Great Bulgaria", "draw:h FFFFFF 2F6B4F B03A2E", 0.8, 0, 22, 46, "UKR@30,44,41,50 " + BlackSea)
            .Add("KHZ", "Khazars", "draw:h 2B6CB0;star F2C14E .5 .5 .3", 0.8, 0, 26, 48, "RUS=Volgograd+Astrakhan+Republic_of_Kalmykia+Stavropol_Krai " + Caucasus)
            .Add("KAZ", "Western Turks", "draw:h 3D9BC1;disc FFFFFF .5 .5 .22", 3.5, 0, 55, 48, "KAZ KGZ TJK UZB AFG=Badakhshan+Takhar+Kunduz+Balkh+Baghlan+Samangan")
            .Add("MNG", "Xueyantuo Khanate", "draw:h 2B6CB0 F3E3C3", 0.7, 0, 35, 46, "MNG RUS=Republic_of_Buryatia+Tuva_Republic")
            .Add("CHN", "Tang Empire", "draw:h D6A51E;disc B5121B .5 .5 .26", 40, 18, 300, 66, "CHN HKG MAC " + NorthVietnam)
            .More("KAZ", "CHN=Xinjiang")
            .More("SIB", "CHN=Heilongjiang")
            .Add("TYH", "Tuyuhun", null, 0.5, 0, 0, 36, "CHN=Qinghai")
            .Add("TIB", "Tibetan Empire", "draw:h B5121B F2C14E", 2, 0, 50, 52, "CHN=Tibet BTN")
            .Add("PRK", "Goguryeo", "draw:h B5121B;disc F2C14E .5 .5 .24", 3, 0, 60, 58, "PRK CHN=Liaoning+Jilin KOR=Gangwon")
            .Add("BKJ", "Baekje", "draw:h 2F6B4F;disc FFFFFF .5 .5 .22", 1.5, 0, 22, 46, "KOR@126,33,127.45,38")
            .Add("KOR", "Silla", "draw:h F2C14E;disc 2B6CB0 .5 .5 .22", 1.5, 0, 24, 50, "KOR@127.6,34.8,130,37.2")
            .Add("JPN", "Yamato Japan", "draw:h FFFFFF;disc B5121B .5 .5 .28", 5, 0, 40, 44, "JPN")
            .Add("IND", "Harsha's Empire", "draw:h F28C28;disc FFFFFF .5 .5 .22", 28, 11, 120, 48, "IND BGD NPL")
            .Add("CHK", "Chalukya Empire", "draw:h 7A1020;disc F2C14E .5 .5 .24", 12, 5, 70, 50, "IND=Maharashtra+Karnataka+Telangana+Goa+Gujarat+Dadra_and_Nagar_Haveli_and_Daman_and_Diu")
            .Add("PAL", "Pallava and Pandya Kingdoms", "draw:h 2F6B4F;star F2C14E .5 .5 .3", 8, 3, 40, 44, "IND=Andhra_Pradesh+Tamil_Nadu+Kerala+Puducherry")
            .Add("KMR", "Kamarupa", null, 1.5, 0, 0, 36, Assam)
            .Add("KAS", "Kashmir", "draw:h FFFFFF 2B6CB0", 1.2, 0, 14, 42, Kashmir)
            .Add("PAK", "Kingdom of Sindh", "draw:h D98324 FFFFFF", 4, 0, 30, 42, "PAK@60,23,74,34.7")
            .Add("AFG", "Kabul Kingdom", "draw:h 3B6EA8;disc F3E3C3 .5 .5 .2", 1.6, 0, 22, 44, "AFG@64,29,72,35.5")
            .Add("LKA", "Anuradhapura", "draw:h F2C14E 7A1020", 0.8, 0, 10, 38, "LKA")
            .Add("MMR", "Pyu Cities", null, 1.2, 0, 14, 38, "MMR")
            .Add("THA", "Dvaravati", null, 1, 0, 12, 36, "THA LAO")
            .Add("KHM", "Chenla", "draw:h 7A1020;disc FFFFFF .5 .5 .2", 1.2, 0, 18, 42, "KHM")
            .Add("VNM", "Champa", null, 0.7, 0, 12, 42, "VNM@102,8,110,16.9")
            .Add("IDN", "Kingdoms of the Southern Islands", null, 4, 0, 24, 36, Islands)
            .Add("IRN", "Sasanian Persia", "draw:h 5B2A86;star F2C14E .5 .5 .42;disc B5121B .5 .5 .1", 14, 11, 105, 60, "IRN IRQ KWT AZE TKM AFG=Herat+Farah+Nimruz+Badghis+Faryab PAK=Balochistan")
            .Add("TUR", "Byzantine Rome", "draw:h 7B1E3A;cross F2C14E .5 .12", 17, 15, 120, 62, "TUR GRC BGR ALB CYP CYN SYR LBN ISR PSX JOR EGY ARM GEO TUN MLT " + NorthAlgeria + " " + WestLibya + " " + Cyrenaica + " " + Sicily + " " + Sardinia
                + " ITA=Rome+Latina+Frosinone+Ravenna+Ferrara+Bologna+Rimini+Forlì-Cesena+Pesaro_and_Urbino+Ancona+Perugia+Terni+Naples+Lecce+Brindisi+Venice+Liguria+Savona VAT FRA=Haute-Corse+Corse-du-Sud RUS=Sevastopol")
            .Add("SAU", "Rashidun Caliphate", "draw:h 111111", 6, 4, 60, 88, "SAU YEM OMN ARE QAT BHR")
            .Add("DZA", "Berber Kingdoms", "draw:h 3B6EA8 2F6B4F F2C14E", 3, 0, 45, 42, Berbers)
            .Add("MLI", "Wagadu", "draw:h F2C14E 2F6B4F", 1.2, 0, 16, 38, "MLI MRT")
            .Add("TCD", "Peoples of Lake Chad", null, 0.8, 0, 0, 28, "TCD NER")
            .Add("SDN", "Makuria and Alodia", "draw:h F2C14E;cross 7B1E3A .5 .14", 2, 0, 30, 52, "SDN SDS")
            .Add("ETH", "Aksum", "draw:h 2F6B4F;cross F2C14E .5 .14", 2.5, 0, 30, 46, "ETH ERI DJI");

        /// <summary>The year 1219: Genghis Khan turns west.</summary>
        public static Era Of1219() => new Era
            {
                Year = 1219, Month = 6, Title = "The storm from the steppe", PeopleShare = 0.046, MoneyPerMillion = 400, Range = 4f, Old = true, OldNames = History.Names(Empty),
                Friends = new[] { "IRQ EGY", "FRA LAT", "DEU SIC" },
                Wars = new[] { (4, "MNG", "UZB"), (4, "MNG", "JIN"), (47, "MNG", "RUS"), (79, "MNG", "XIX") },
            }
            .FarLands("Toltec Cities", "Maya Cities", "Chimu and Andean Peoples", "Yoruba and Akan Cities")
            .Add("RUS", "Rus Principalities", "draw:h B5121B;disc F2C14E .5 .5 .2", 6, 3, 60, 56, "RUS BLR UKR=Volyn+Rivne+Zhytomyr+Kyiv+Chernihiv+Sumy+Lviv+Ternopil+Ivano-Frankivsk+Khmelnytskyi+Chernivtsi")
            .Add("NOV", "Novgorod Republic", "draw:h FFFFFF 3B6EA8", 1, 0.7, 18, 52, "RUS=Novgorod+Pskov+Leningrad+Saint_Petersburg+Karelia+Arkhangelsk+Vologda+Murmansk+Komi_Republic+Nenets_Autonomous_Okrug+Kirov")
            .Add("VBU", "Volga Bulgaria", "draw:h 2F6B4F FFFFFF", 1.2, 0, 25, 52, "RUS=Republic_of_Tatarstan+Ulyanovsk+Samara+Chuvash_Republic+Mari_El_Republic+Bashkortostan+Penza+Republic_of_Mordovia+Udmurt_Republic+Saratov+Orenburg+Perm_Krai")
            .Add("SIB", "Siberian Peoples", null, 0.7, 0, 0, 24, Siberia)
            .Add("UKR", "Cumans", "draw:h 3B6EA8;moon F2C14E .5 .5 .28 3B6EA8", 1.8, 0, 50, 48, "UKR=Odessa+Kherson+Mykolaiv+Zaporizhzhia+Donetsk+Luhansk+Dnipropetrovsk+Kharkiv+Poltava+Kirovohrad+Cherkasy+Vinnytsia MDA KAZ RUS=Volgograd+Astrakhan+Republic_of_Kalmykia+Stavropol_Krai " + BlackSea)
            .Add("ALN", "Alania", "draw:h FFFFFF B5121B F2C14E", 0.6, 0, 14, 46, Caucasus)
            .Add("LTU", "Lithuania", "draw:h B5121B;cross FFFFFF .5 .1", 0.6, 0, 14, 50, "LTU")
            .Add("LVA", "Livonian Order", "draw:h FFFFFF;cross B5121B .5 .14", 0.4, 0, 8, 56, "LVA")
            .Add("PRU", "Old Prussians", null, 0.3, 0, 8, 42, "RUS=Kaliningrad POL=Warmian-Masurian_Voivodeship")
            .Add("POL", "Polish Duchies", "draw:h B5121B;disc FFFFFF .5 .5 .26", 2, 1, 26, 50, "POL")
            .More("PRU", "POL=Warmian-Masurian_Voivodeship")
            .Add("DNK", "Denmark", "dk", 1.2, 0.8, 20, 54, "DNK EST DEU=Schleswig-Holstein")
            .Add("SWE", "Sweden", "draw:h 3B6EA8;bar F2C14E .5 .12", 0.8, 0.4, 14, 48, "SWE FIN ALD")
            .Add("NOR", "Norway", "draw:h B5121B;disc F2C14E .5 .5 .22", 0.5, 0.3, 10, 48, "NOR FRO")
            .Add("DEU", "Holy Roman Empire", "draw:h F2C14E;disc 111111 .5 .5 .28", 14, 8, 90, 60, "DEU AUT CZE NLD@3,50,8,54 BEL LUX CHE LIE SVN ITA SMR")
            .More("DNK", "DEU=Schleswig-Holstein")
            .Add("SIC", "Kingdom of Sicily", "draw:h FFFFFF;disc 111111 .5 .5 .26", 2.5, 1.6, 24, 52, SouthItaly + " " + Sicily + " MLT")
            .Add("PAP", "Papal States", "draw:v F2C14E FFFFFF", 1.2, 0.8, 8, 42, "ITA=Rome+Viterbo+Rieti+Perugia+Terni+Frosinone+Latina+Ancona+Macerata+Ravenna+Forlì-Cesena VAT")
            .Add("FRA", "Kingdom of France", "draw:h 1F3A93;disc F2C14E .3 .68 .09;disc F2C14E .7 .68 .09;disc F2C14E .5 .3 .09", 13, 7, 80, 62, Gaul + " MCO")
            .More("DEU", "FRA=Savoie+Haute-Savoie+Isère+Doubs+Jura+Bas-Rhin+Haut-Rhin+Vosges")
            .Add("GBR", "Kingdom of England", "draw:h B5121B;bar F2C14E .25 .1;bar F2C14E .5 .1;bar F2C14E .75 .1", 5, 3.2, 40, 58, "GBR IRL IMN JEY GGY FRA=Gironde+Landes+Pyrenees-Atlantics+Charente-Maritime")
            .Add("SCO", "Kingdom of Scotland", "draw:h F2C14E;saltire B5121B .1", 0.6, 0.3, 12, 48, "GBR@-8,55.28,0,61")
            .Add("ESP", "Castile and Leon", "draw:h B5121B FFFFFF;disc F2C14E .25 .72 .14", 4, 2, 40, 56, "ESP AND")
            .Add("ARA", "Crown of Aragon", "draw:h F2C14E B5121B F2C14E B5121B F2C14E B5121B F2C14E", 1, 0.7, 14, 54, "ESP=Huesca+Lleida+Girona+Barcelona+Tarragona+Zaragoza+Teruel FRA=Pyrénées-Orientales")
            .Add("PRT", "Kingdom of Portugal", "draw:h FFFFFF;cross 1F3A93 .5 .14", 0.9, 0.5, 12, 50, "PRT")
            .Add("MAR", "Almohad Caliphate", "draw:h B5121B;disc FFFFFF .5 .5 .24", 8, 4, 70, 50, "MAR SAH DZA TUN GIB " + WestLibya + " LBY@9,20,27,29.8 ESP=Cádiz+Huelva+Seville+Córdoba+Jaén+Granada+Málaga+Almería+Murcia+Alicante+Valencia+Castellón+Badajoz+Balearic_Islands+Ceuta+Melilla")
            .Add("HUN", "Kingdom of Hungary", "draw:h B5121B FFFFFF B5121B FFFFFF B5121B FFFFFF", 2.5, 1.4, 36, 56, "HUN SVK HRV BIH $TRANSYLVANIA $VOJVODINA UKR=Zakarpattia")
            .Add("VNC", "Venice", "draw:h 9B1B1B;disc E9B93A .42 .5 .22;bar E9B93A .08 .05;bar E9B93A .92 .05", 0.8, 0.9, 16, 58, "ITA=Venice+Treviso+Padua+Rovigo HRV=Istria+Zadar+Split-Dalmatia+Dubrovnik-Neretva")
            .Add("BGR", "Bulgarian Empire", "draw:h 7A1020;disc F2C14E .5 .5 .22", 2, 1, 30, 52, "BGR MKD ROU@22.1,43.5,30,45.7 ROU@24.8,45.7,29,48.3")
            .More("HUN", "$TRANSYLVANIA")
            .Add("SRB", "Serbia", "draw:h B5121B;cross FFFFFF .5 .12", 0.7, 0.4, 12, 48, "SRB@18.9,42,22.9,44.95 KOS MNE")
            .Add("LAT", "Latin Empire", "draw:h B5121B;cross F2C14E .5 .12", 1.4, 0.9, 16, 44, "GRC TUR=Istanbul+Çanakkale " + TurkishThrace)
            .Add("EPR", "Epirus", "draw:h F2C14E;disc 7A1020 .5 .5 .24", 0.6, 0.3, 12, 48, "ALB GRC=Epirus+West_Macedonia+West_Greece+Thessalia")
            .More("VNC", "GRC=Crete+Ionian_Islands")
            .Add("TRM", "Sultanate of Rum", "draw:h 3B6EA8;disc FFFFFF .5 .5 .24", 5, 2.8, 55, 54, "TUR@29.5,35.5,45,42.3")
            .Add("NCA", "Empire of Nicaea", "draw:h 7B1E3A;cross F2C14E .5 .12", 1.6, 1, 22, 54, "TUR=Bursa+Balıkesir+İzmir+Aydın+Manisa+Bilecik+Yalova+Kocaeli+Sakarya+Muğla+Düzce+Denizli+Uşak")
            .Add("TRB", "Empire of Trebizond", "draw:h F2C14E;disc B5121B .5 .5 .22", 0.4, 0.3, 8, 46, "TUR=Trabzon+Rize+Giresun+Artvin")
            .Add("GEO", "Kingdom of Georgia", "draw:h FFFFFF;cross B5121B .5 .16", 2, 1.2, 40, 58, "GEO ARM TUR=Kars+Ardahan+Iğdır")
            .Add("EGY", "Ayyubid Sultanate", "draw:h F2C14E;disc B5121B .5 .5 .2", 7, 4.6, 75, 62, "EGY SYR JOR ISR PSX YEM $HEJAZ " + Cyrenaica + " TUR=Diyarbakır+Mardin+Şanlıurfa+Batman+Siirt+Bitlis+Muş+Van+Hakkâri+Şırnak")
            .Add("CRU", "Crusader Kingdoms", "draw:h FFFFFF;cross F2C14E .5 .16", 0.5, 0.4, 14, 58, "LBN CYP CYN TUR=Hatay")
            .Add("SAU", "Arabian Tribes", "draw:h 2F6B4F FFFFFF", 1, 0, 14, 38, "SAU=Eastern+Northern_Borders+Al-Jowf+Najran+Jazan+Riyadh+Al-Qassim+Ha'il BHR QAT")
            .Add("OMN", "Oman", "draw:h B5121B FFFFFF", 0.5, 0, 10, 42, "OMN ARE")
            .Add("UZB", "Khwarazmian Empire", "draw:h 111111;moon F2C14E .5 .5 .28 111111", 17, 11, 190, 60, "UZB TKM TJK AFG IRN KAZ=Turkistan+Kyzylorda+Mangystau+Baikonur+Jambyl")
            .Add("AZE", "Atabegs of Azerbaijan", "draw:h 2B7A78", 1.6, 0.9, 22, 44, "AZE IRN=East_Azerbaijan+West_Azerbaijan+Ardabil")
            .Add("IRQ", "Abbasid Caliphate", "draw:h 111111", 2.5, 1.8, 30, 46, "IRQ KWT IRN=Khuzestan+Ilam")
            .Add("IND", "Delhi Sultanate", "draw:h 2F6B4F;bar 111111 .5 .16", 45, 18, 170, 56, "IND BGD PAK")
            .More("UZB", "PAK=Balochistan+Khyber_Pakhtunkhwa+Federally_Administered_Tribal_Areas")
            .Add("KAS", "Kashmir", "draw:h FFFFFF 2B6CB0", 1.5, 0, 12, 42, Kashmir)
            .Add("YAD", "Yadava Kingdom", "draw:h F28C28;star FFFFFF .5 .5 .28", 12, 5, 60, 48, "IND=Maharashtra+Goa+Madhya_Pradesh")
            .Add("KAK", "Kakatiya Kingdom", "draw:h B5121B;disc F2C14E .5 .5 .22", 9, 4, 45, 48, "IND=Telangana+Andhra_Pradesh")
            .Add("ORI", "Eastern Ganga Kingdom", "draw:h F2C14E 7A1020", 6, 2.4, 35, 46, "IND=Odisha+Chhattisgarh")
            .Add("HOY", "Hoysala Kingdom", "draw:h 2F6B4F F2C14E", 5, 2.4, 35, 48, "IND=Karnataka")
            .Add("CHO", "Chola and Pandya Kingdoms", "draw:h B5121B;star F2C14E .5 .5 .3", 8, 3.6, 45, 48, "IND=Tamil_Nadu+Kerala+Puducherry")
            .Add("KMR", "Kamarupa", null, 2, 0, 14, 40, Assam + " BTN")
            .Add("LKA", "Polonnaruwa", "draw:h F2C14E 7A1020", 1, 0, 10, 38, "LKA")
            .Add("NPL", "Nepal", "draw:h B5121B;moon FFFFFF .5 .5 .26 B5121B", 1, 0, 10, 42, "NPL")
            .Add("CHN", "Song China", "draw:h B5121B;disc F2C14E .5 .5 .24", 78, 52, 460, 58, "CHN HKG MAC")
            .Add("JIN", "Jin Dynasty", "draw:h D6A51E;disc 111111 .5 .5 .22", 34, 19, 290, 60, "CHN=Henan+Shaanxi+Shandong+Shanxi+Hebei")
            .Add("MNC", "Eastern Xia", "draw:h 3B6EA8 111111", 2, 0, 30, 44, "CHN=Liaoning+Jilin+Heilongjiang RUS=Primorsky_Krai")
            .Add("XIX", "Western Xia", "draw:h FFFFFF;disc B5121B .5 .5 .24", 3, 1.5, 60, 54, "CHN=Ningxia+Gansu")
            .Add("DAL", "Dali Kingdom", "draw:h 7B1E3A F3E3C3", 2.5, 0, 25, 44, "CHN=Yunnan")
            .Add("TIB", "Tibet", "draw:h B5121B F2C14E", 1.5, 0, 22, 42, "CHN=Tibet+Qinghai")
            .Add("KOR", "Goryeo", "draw:h FFFFFF;disc B5121B .5 .5 .24", 4, 1.8, 45, 52, "KOR PRK")
            .Add("JPN", "Kamakura Japan", "draw:h FFFFFF;disc 111111 .5 .5 .26", 7, 3.4, 70, 60, "JPN")
            .Add("MMR", "Pagan Kingdom", "draw:h F2C14E;disc FFFFFF .5 .5 .22", 2, 0, 28, 46, "MMR")
            .Add("KHM", "Khmer Empire", "draw:h 7A1020;disc FFFFFF .5 .5 .22", 3.5, 1.5, 45, 50, "KHM THA LAO")
            .Add("VNM", "Dai Viet", "draw:h F2C14E;disc B5121B .5 .5 .2", 2.5, 1, 35, 54, NorthVietnam)
            .Add("CMP", "Champa", "draw:h 2B7A78 FFFFFF", 1, 0, 16, 46, "VNM@102,8,110,16.9")
            .Add("IDN", "Srivijaya and Java", "draw:h B5121B FFFFFF B5121B", 6, 2.4, 40, 42, Islands)
            .Add("MLI", "Sosso Empire", "draw:h F2C14E 2F6B4F", 3, 1.6, 30, 44, "MLI MRT")
            .Add("TCD", "Kanem", "draw:h 2F6B4F F2C14E", 1.6, 0, 24, 42, "TCD NER")
            .Add("SDN", "Makuria and Alodia", "draw:h F2C14E;cross 7B1E3A .5 .14", 2, 0, 24, 44, "SDN SDS")
            .Add("ETH", "Zagwe Ethiopia", "draw:h 2F6B4F;cross F2C14E .5 .14", 2.5, 0, 30, 44, "ETH ERI")
            .Add("ZWE", "Great Zimbabwe", "draw:h 2F6B4F;disc F2C14E .5 .5 .22", 0.7, 0, 10, 36, "ZWE")
            .Add("MNG", "Mongol Empire", "draw:h 2B6CB0;moon FFFFFF .5 .42 .22 2B6CB0;disc FFFFFF .5 .74 .09", 5, 4, 100, 94, "MNG CHN=Inner_Mongolia+Xinjiang+Beijing+Tianjin KAZ=East_Kazakhstan+Almaty KGZ RUS=Republic_of_Buryatia+Tuva_Republic+Altai_Republic+Republic_of_Khakassia+Zabaykalsky_Krai");

        /// <summary>The year 334 BC: Alexander crosses into Asia.</summary>
        public static Era Of334BC() => new Era
            {
                Year = -334, Month = 1, Title = "To the end of the world", PeopleShare = 0.019, MoneyPerMillion = 340, Range = 3f, Old = true, OldNames = History.Names(Empty),
                Friends = new[] { "MKD EPI" },
                Wars = new[] { (4, "MKD", "IRN"), (93, "MKD", "PAK") },
            }
            .FarLands("Cities of Oaxaca", "Early Maya Cities", "Chavin and Paracas", "Nok Culture")
            .Add("RUS", "Forest Peoples", null, 1.2, 0, 0, 24, "RUS FIN ALD EST BLR LTU LVA")
            .Add("SIB", "Siberian Peoples", null, 0.5, 0, 0, 22, Siberia)
            .Add("DEU", "Germanic Tribes", "draw:h 5A3A22 E9DFC7", 1.6, 0, 0, 36, "NOR SWE DNK NLD@3,50,8,54 DEU POL")
            .Add("FRA", "Celtic Tribes", "draw:h 2F6B4F;disc F2C14E .5 .5 .26", 7, 0, 85, 46, Gaul + " BEL LUX CHE LIE MCO AUT CZE SVK DEU=Bavaria+Baden-Württemberg+Rhineland-Palatinate+Saarland+Hesse+Thuringia ITA@6.5,44.4,14,47")
            .Add("GBR", "Celts of Britain", "draw:h 2B6CB0;disc FFFFFF .5 .5 .24", 1.2, 0, 16, 40, "GBR IRL IMN")
            .Add("ESP", "Iberian Tribes", "draw:h B5482A F2C14E", 3.5, 0, 45, 44, Iberia)
            .Add("ROU", "Getae and Dacians", "draw:h 111111 F2C14E", 1.2, 0, 24, 44, "ROU HUN MDA")
            .Add("SRB", "Illyrian Tribes", "draw:h 7A1020 E9DFC7", 0.9, 0, 22, 44, "SRB KOS MNE BIH HRV SVN")
            .Add("SAM", "Samnites and Greek Cities", "draw:h E9DFC7 3B6EA8", 2, 1.4, 34, 50, "ITA@11.9,37.8,19,44.4 SMR")
            .Add("ETR", "Etruscan Cities", "draw:h 7A1020;disc E9DFC7 .5 .5 .22", 0.8, 0.6, 12, 44, "ITA=Florence+Siena+Pisa+Livorno+Grosseto+Arezzo+Prato+Pistoia+Lucca+Massa-Carrara+Perugia+Terni+Viterbo+La_Spezia")
            .Add("ITA", "Roman Republic", "draw:h B5121B;disc F2C14E .5 .5 .2", 1.2, 0.8, 34, 64, "ITA=Rome+Latina+Frosinone+Caserta+Naples+Rieti VAT")
            .Add("SIC", "Syracuse", "draw:h FFFFFF;disc B5482A .5 .5 .24", 0.6, 0.6, 12, 50, Sicily)
            .Add("CAR", "Carthage", "draw:h FFFFFF;disc 7B1E3A .5 .42 .2;moon 7B1E3A .5 .74 .13 FFFFFF", 3.5, 3.4, 60, 58, "TUN MLT " + NorthAlgeria + " " + WestLibya + " " + Sardinia + " FRA=Haute-Corse+Corse-du-Sud ITA=Trapani+Palermo+Agrigento ESP=Cádiz+Málaga+Granada+Almería+Murcia+Balearic_Islands+Ceuta+Melilla GIB")
            .Add("DZA", "Numidians and Moors", "draw:h F2C14E 5A3A22", 1.6, 0, 30, 40, Berbers)
            .Add("UKR", "Scythians", "draw:h F2C14E;star 7A1020 .5 .5 .3", 1.5, 0, 45, 50, "UKR " + BlackSea)
            .Add("SRM", "Sarmatians", "draw:h B5121B F2C14E B5121B", 0.8, 0, 24, 46, "RUS=Volgograd+Astrakhan+Republic_of_Kalmykia+Stavropol_Krai+Saratov+Orenburg+Samara " + Caucasus)
            .Add("KAZ", "Saka", "draw:h 2B7A78;disc F2C14E .5 .5 .24", 1.2, 0, 45, 50, "KAZ KGZ")
            .Add("GEO", "Colchis and Iberia", "draw:h E9DFC7 7A1020", 0.6, 0, 10, 42, "GEO")
            .Add("MNG", "Steppe Nomads", "draw:h 2B6CB0 5A3A22", 0.9, 0, 35, 48, "MNG CHN=Inner_Mongolia")
            .Add("DHU", "Donghu", null, 0.6, 0, 12, 40, "CHN=Heilongjiang+Jilin")
            .Add("XIN", "Yuezhi", "draw:h F28C28 E9DFC7", 0.8, 0, 24, 46, "CHN=Xinjiang")
            .Add("TIB", "Qiang Tribes", null, 0.6, 0, 10, 36, "CHN=Tibet+Qinghai BTN NPL")
            .Add("CHU", "State of Chu", "draw:h B5121B;disc 111111 .5 .5 .24", 9, 4.4, 130, 54, "CHN=Hubei+Hunan+Anhui+Jiangxi+Jiangsu+Shanghai")
            .Add("QIN", "State of Qin", "draw:h 111111;disc E9DFC7 .5 .5 .22", 6, 3, 130, 64, "CHN=Shaanxi+Gansu+Ningxia")
            .Add("WEI", "Wei, Han and Zhao", "draw:h 3B6EA8;disc F2C14E .5 .5 .22", 10, 5, 150, 56, "CHN=Shanxi+Henan+Hebei")
            .Add("QIS", "State of Qi", "draw:h 5B2A86;disc F2C14E .5 .5 .22", 5, 2.8, 80, 56, "CHN=Shandong")
            .Add("YAN", "State of Yan", "draw:h 2B7A78;disc FFFFFF .5 .5 .22", 2.5, 1.2, 45, 48, "CHN=Beijing+Tianjin+Liaoning")
            .Add("SHU", "Shu and Ba", "draw:h 2F6B4F;disc F2C14E .5 .5 .22", 3, 1.2, 30, 42, "CHN=Sichuan+Chongqing+Guizhou+Yunnan")
            .Add("YUE", "Yue Peoples", "draw:h 2B6CB0;disc F2C14E .5 .5 .22", 3, 1.2, 30, 42, "CHN=Zhejiang+Fujian+Guangdong+Guangxi+Hainan+Paracel_Islands HKG MAC VNM")
            .Add("KOR", "Gojoseon", "draw:h FFFFFF;disc 2B6CB0 .5 .5 .24", 1.5, 0, 20, 44, "KOR PRK")
            .Add("JPN", "Yayoi Japan", "draw:h E9DFC7;disc B5482A .5 .5 .26", 0.6, 0, 8, 34, "JPN")
            .Add("IND", "Nanda Empire", "draw:h F28C28;star 7A1020 .5 .5 .32", 26, 12, 210, 56, "IND BGD")
            .Add("KLG", "Kalinga", "draw:h 2F6B4F;disc FFFFFF .5 .5 .22", 4, 1.6, 45, 48, "IND=Odisha+Chhattisgarh")
            .Add("DEC", "Peoples of the Deccan", "draw:h E9DFC7 F28C28", 6, 0, 45, 40, "IND=Maharashtra+Karnataka+Telangana+Andhra_Pradesh+Goa")
            .Add("TAM", "Tamil Kingdoms", "draw:h B5121B;star F2C14E .5 .5 .3", 3, 1.2, 30, 44, "IND=Tamil_Nadu+Kerala+Puducherry")
            .Add("LKA", "Anuradhapura", "draw:h F2C14E 7A1020", 0.4, 0, 6, 36, "LKA")
            .Add("PAK", "Porus and the Indus Kings", "draw:h FFFFFF;disc F28C28 .5 .5 .26", 6, 2.6, 60, 54, "PAK KAS IND=Punjab+Jammu_and_Kashmir+Ladakh+Himachal_Pradesh+Chandigarh+Rajasthan")
            .Add("MMR", "Peoples of the Irrawaddy", null, 0.6, 0, 0, 30, "MMR")
            .Add("THA", "Ban Chiang Peoples", null, 0.8, 0, 0, 30, "THA LAO KHM")
            .Add("IDN", "Southern Islands", null, 2, 0, 0, 28, Islands)
            .Add("MLI", "Tichitt Peoples", null, 0.5, 0, 0, 26, "MLI MRT")
            .Add("TCD", "Garamantes", "draw:h F2C14E;disc 5A3A22 .5 .5 .2", 0.5, 0, 8, 36, "TCD NER LBY=Murzuq+Ghat+Sabha+Wadi_al_Hayaa")
            .Add("SDN", "Kingdom of Kush", "draw:h F2C14E;disc B5482A .5 .5 .26", 1.2, 0.6, 24, 50, "SDN SDS")
            .Add("ETH", "Highlands of Punt", "draw:h 2F6B4F E9DFC7", 0.9, 0, 12, 38, "ETH ERI DJI")
            .Add("YEM", "Saba", "draw:h B5482A;moon F2C14E .5 .5 .26 B5482A", 1.2, 0.8, 16, 46, "YEM")
            .Add("SAU", "Arab Tribes", "draw:h 2F6B4F F3E3C3", 1, 0, 16, 40, "SAU OMN ARE QAT BHR")
            .Add("IRN", "Achaemenid Persia", "draw:h 7A1020;disc F2C14E .5 .5 .26;star 7A1020 .5 .5 .2", 24, 17, 260, 56, "IRN IRQ KWT TUR CYP CYN SYR LBN ISR PSX JOR EGY ARM AZE AFG TKM UZB TJK PAK=Balochistan " + Cyrenaica)
            .Add("MKD", "Macedon and the Greeks", "draw:h 1F3A93;star F2C14E .5 .5 .42;disc F2C14E .5 .5 .18", 5, 4.2, 75, 96, "MKD GRC BGR " + TurkishThrace)
            .Add("EPI", "Epirus", "draw:h FFFFFF;disc 3B6EA8 .5 .5 .24", 0.4, 0.2, 12, 52, "ALB GRC=Epirus");

        /// <summary>January 1812: Napoleon is the master of Europe, and looks east.</summary>
        public static Era Of1812()
        {
            var era = History.Of1812();
            era.Month = 1;
            era.Title = "The master of Europe";
            // Prussia and Austria had to march with Napoleon in 1812. They changed sides in 1813.
            era.Friends = new[] { "FRA ITA NAP RHN POL DNK CHE PRU AUT", "GBR ESP PRT", "GBR SIC" };
            // The colonies far away look after themselves: this war is about Europe.
            void Home(string id, double people, double money, double army)
            {
                var p = era.Find(id);
                p.People = people; p.Money = money; p.Army = army;
            }
            Home("GBR", 18.5, 33, 300);
            Home("ESP", 11, 9, 130);
            Home("PRT", 3.2, 2.4, 60);
            era.Add("MEX", "New Spain", "draw:h FFFFFF;saltire B5121B .09", 8.5, 6, 35, 44, "MEX GTM HND SLV NIC CRI PAN CUB PRI DOM PHL GUM MNP $SPANISH_WEST")
                .Add("COL", "New Granada and Peru", "draw:h F2C14E;saltire B5121B .09", 5, 4, 35, 44, "COL VEN ECU PER BOL CHL")
                .Add("BRA", "Colony of Brazil", "draw:h FFFFFF;disc F2C14E .5 .5 .28;disc 1B4F9C .5 .5 .2", 4, 2.6, 30, 46, "BRA")
                .Add("AGO", "Portuguese Africa", "draw:h FFFFFF;disc C8102E .5 .5 .26;disc FFFFFF .5 .5 .16", 3, 1, 14, 42, "AGO MOZ GNB")
                .Add("BGD", "East India Company", "draw:h C8102E FFFFFF C8102E FFFFFF C8102E FFFFFF C8102E;canton gb", 52, 24, 180, 60,
                     "BGD LKA IND=West_Bengal+Bihar+Jharkhand+Odisha+Uttar_Pradesh+Andhra_Pradesh+Tamil_Nadu+Kerala+Assam+Meghalaya+Tripura+Karnataka IDN=Jakarta+Banten+West_Java+Central_Java+East_Java+Yogyakarta+Maluku+North_Maluku")
                .Add("ZAF", "Cape Colony", "draw:h C8102E;canton gb", 0.3, 0.2, 10, 52, "ZAF=Western_Cape+Northern_Cape+Eastern_Cape")
                .Add("AUS", "New South Wales", "draw:h 1B4F9C;canton gb", 0.2, 0.1, 6, 50, "AUS=New_South_Wales+Tasmania+Victoria+Queensland")
                .Add("GUY", "British Guiana", "draw:h 1C7C3C;canton gb", 0.2, 0.2, 5, 50, "GUY SUR")
                .Add("SLE", "Freetown Colony", "draw:h FFFFFF;canton gb", 0.6, 0.2, 5, 46, "SLE")
                .Add("FJI", "South Sea Islands", "", 0.4, 0.1, 4, 34, "FJI SLB KIR TUV TON VUT NRU")
                .Add("GRL", "Greenland", "", 0.01, 0.005, 1, 20, "GRL")
                .More("CAN", "USA=Oregon+Idaho USA@-125,45.6,-117,49.1");
            era.Wars = new[] { (0, "FRA", "GBR"), (5, "FRA", "RUS"), (5, "USA", "CAN") };
            return era;
        }
    }
}

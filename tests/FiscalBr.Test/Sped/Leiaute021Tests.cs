using System;
using System.Collections.Generic;
using System.Linq;
using FiscalBr.Common.Sped;
using B1 = FiscalBr.EFDFiscal.Bloco1;
using BC = FiscalBr.EFDFiscal.BlocoC;
using BD = FiscalBr.EFDFiscal.BlocoD;
using BE = FiscalBr.EFDFiscal.BlocoE;

namespace FiscalBr.Test.Sped
{
    /// <summary>
    ///     Campos novos do leiaute 021 da EFD ICMS/IPI (NT EFD ICMS IPI 2026.001, Guia Prático 3.2.5,
    ///     a partir de 01/01/2027): IND_BENEFICIO no C197, C597, D197 e D737 (campo 09) e no E111, E220
    ///     e 1921 (campo 05); COD_PROD no C180 (campo 12).
    ///     Até o leiaute 020 os registros têm de sair exatamente como saíam.
    /// </summary>
    public class Leiaute021Tests
    {
        private static readonly DateTime Dezembro2026 = new DateTime(2026, 12, 1);
        private static readonly DateTime Janeiro2027 = new DateTime(2027, 1, 1);

        private const string CodigoProdutoDoTeste = "PROD-001";

        /// <summary>Registro e quantidade de campos (com o REG) até o leiaute 020.</summary>
        public static IEnumerable<object[]> RegistrosComCampoNovo()
        {
            yield return new object[] { "C180", 11 };
            yield return new object[] { "C197", 8 };
            yield return new object[] { "C597", 8 };
            yield return new object[] { "D197", 8 };
            yield return new object[] { "D737", 8 };
            yield return new object[] { "E111", 4 };
            yield return new object[] { "E220", 4 };
            yield return new object[] { "1921", 4 };
        }

        public static IEnumerable<object[]> RegistrosComIndicadorOpcional()
        {
            yield return new object[] { "C197" };
            yield return new object[] { "C597" };
            yield return new object[] { "D197" };
            yield return new object[] { "D737" };
        }

        public static IEnumerable<object[]> RegistrosComIndicadorObrigatorio()
        {
            yield return new object[] { "E111" };
            yield return new object[] { "E220" };
            yield return new object[] { "1921" };
        }

        private static RegistroSped Criar(string registro, int? indicador = 0)
        {
            switch (registro)
            {
                case "C180":
                    return new BC.RegistroC180
                    {
                        CodRespRet = 1,
                        QuantConv = 2m,
                        Unid = "UN",
                        VlUnitConv = 10m,
                        VlUnitIcmsOpConv = 1m,
                        VlUnitBcIcmsStConv = 12m,
                        VlUnitIcmsStConv = 1m,
                        CodProd = CodigoProdutoDoTeste
                    };
                case "C197":
                    return new BC.RegistroC197 { CodAj = "PR10000001", VlIcms = 10m, IndBeneficio = indicador };
                case "C597":
                    return new BC.RegistroC597 { CodAj = "PR10000001", VlIcms = 10m, IndBeneficio = indicador };
                case "D197":
                    return new BD.RegistroD197 { CodAj = "PR10000001", VlIcms = 10m, IndBeneficio = indicador };
                case "D737":
                    return new BD.RegistroD737 { CodAj = "PR10000001", VlIcms = 10m, IndBeneficio = indicador };
                case "E111":
                    return new BE.RegistroE111 { CodAjApur = "PR000001", VlAjApur = 10m, IndBeneficio = indicador };
                case "E220":
                    return new BE.RegistroE220 { CodAjApur = "PR100001", VlAjApur = 10m, IndBeneficio = indicador };
                case "1921":
                    return new B1.Registro1921 { CodAjApur = "PR000001", VlAjApur = 10m, IndBeneficio = indicador };
            }

            throw new ArgumentException("Registro sem campo novo no leiaute 021: " + registro);
        }

        /// <summary>Campos da linha, do REG ao último, sem as pontas vazias de antes e depois dos pipes.</summary>
        private static string[] Campos(string linha)
        {
            Assert.StartsWith("|", linha);
            Assert.EndsWith("|", linha);

            return linha.Substring(1, linha.Length - 2).Split('|');
        }

        private static string Escrever(ArquivoEFDFiscalV2 arquivo, RegistroSped registro, DateTime competencia)
        {
            return arquivo.EscreverLinha(registro, competencia, true);
        }

        [Theory]
        [MemberData(nameof(RegistrosComCampoNovo))]
        public void Ate020_ORegistroSaiComOsCamposDeAntes(string registro, int camposAte020)
        {
            foreach (var versao in new[] { VersaoLeiauteSped.V19, VersaoLeiauteSped.V20 })
            {
                var arquivo = new ArquivoEFDFiscalV2(versao);

                var campos = Campos(Escrever(arquivo, Criar(registro), Dezembro2026));

                Assert.Equal(registro, campos[0]);
                Assert.Equal(camposAte020, campos.Length);
                Assert.Empty(arquivo.Erros);
            }
        }

        [Theory]
        [MemberData(nameof(RegistrosComCampoNovo))]
        public void No021_ORegistroGanhaUmCampoNoFim(string registro, int camposAte020)
        {
            var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21);

            var campos = Campos(Escrever(arquivo, Criar(registro), Janeiro2027));

            Assert.Equal(registro, campos[0]);
            Assert.Equal(camposAte020 + 1, campos.Length);
            Assert.Equal(registro == "C180" ? CodigoProdutoDoTeste : "0", campos.Last());
            Assert.Empty(arquivo.Erros);
        }

        [Theory]
        [MemberData(nameof(RegistrosComCampoNovo))]
        public void No021_OsCamposDeAntesNaoMudam(string registro, int camposAte020)
        {
            var linha020 = Escrever(new ArquivoEFDFiscalV2(VersaoLeiauteSped.V20), Criar(registro), Dezembro2026);
            var linha021 = Escrever(new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21), Criar(registro), Janeiro2027);

            var campos021 = Campos(linha021);

            Assert.Equal(Campos(linha020), campos021.Take(camposAte020).ToArray());
            Assert.Equal(linha020 + campos021.Last() + "|", linha021);
        }

        [Theory]
        [InlineData(0, "0")]
        [InlineData(1, "1")]
        [InlineData(2, "2")]
        [InlineData(3, "3")]
        [InlineData(9, "9")]
        public void No021_OIndicadorSaiComUmDigito(int indicador, string esperado)
        {
            foreach (var registro in new[] { "C197", "C597", "D197", "D737", "E111", "E220", "1921" })
            {
                var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21);

                var campos = Campos(Escrever(arquivo, Criar(registro, indicador), Janeiro2027));

                Assert.Equal(esperado, campos.Last());
                Assert.Empty(arquivo.Erros);
            }
        }

        [Theory]
        [MemberData(nameof(RegistrosComIndicadorOpcional))]
        public void No021_IndicadorOpcionalNaoInformadoSaiVazio(string registro)
        {
            var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21);

            var campos = Campos(Escrever(arquivo, Criar(registro, null), Janeiro2027));

            Assert.Equal(9, campos.Length);
            Assert.Equal(string.Empty, campos.Last());
            Assert.Empty(arquivo.Erros);
        }

        [Theory]
        [MemberData(nameof(RegistrosComIndicadorObrigatorio))]
        public void No021_IndicadorObrigatorioNaoInformadoEAcusado(string registro)
        {
            var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21);

            Escrever(arquivo, Criar(registro, null), Janeiro2027);

            var erro = Assert.Single(arquivo.Erros);
            Assert.Contains("5 - IND_BENEFICIO", erro);
            Assert.Contains(registro, erro);
        }

        [Theory]
        [MemberData(nameof(RegistrosComIndicadorObrigatorio))]
        public void Ate020_IndicadorNaoInformadoNaoEErro(string registro)
        {
            var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V20);

            var campos = Campos(Escrever(arquivo, Criar(registro, null), Dezembro2026));

            Assert.Equal(4, campos.Length);
            Assert.Empty(arquivo.Erros);
        }

        [Fact]
        public void No021_C180SemCodigoDoProdutoSaiVazio()
        {
            var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21);
            var registro = (BC.RegistroC180)Criar("C180");
            registro.CodProd = null;

            var campos = Campos(Escrever(arquivo, registro, Janeiro2027));

            Assert.Equal(12, campos.Length);
            Assert.Equal(string.Empty, campos.Last());
            Assert.Empty(arquivo.Erros);
        }

        [Fact]
        public void No021_C180CortaOCodigoDoProdutoEm60Caracteres()
        {
            var arquivo = new ArquivoEFDFiscalV2(VersaoLeiauteSped.V21);
            var registro = (BC.RegistroC180)Criar("C180");
            registro.CodProd = new string('A', 60) + "SOBRA";

            var campos = Campos(Escrever(arquivo, registro, Janeiro2027));

            Assert.Equal(new string('A', 60), campos.Last());
        }

        [Fact]
        public void GerarLinhas_No021_C197EE111SaemComOIndicador()
        {
            var arquivo021 = CriarArquivoComAjustes(VersaoLeiauteSped.V21);
            var arquivo020 = CriarArquivoComAjustes(VersaoLeiauteSped.V20);

            arquivo021.GerarLinhas();
            arquivo020.GerarLinhas();

            Assert.Equal("|C197|PR10000001|||0,00|0,00|10,00|0,00|0|", arquivo021.Linhas.Single(l => l.StartsWith("|C197|")));
            Assert.Equal("|E111|PR000001||10,00|0|", arquivo021.Linhas.Single(l => l.StartsWith("|E111|")));
            Assert.Equal("|C197|PR10000001|||0,00|0,00|10,00|0,00|", arquivo020.Linhas.Single(l => l.StartsWith("|C197|")));
            Assert.Equal("|E111|PR000001||10,00|", arquivo020.Linhas.Single(l => l.StartsWith("|E111|")));
            Assert.Equal(arquivo020.Linhas.Count, arquivo021.Linhas.Count);
        }

        private static ArquivoEFDFiscalV2 CriarArquivoComAjustes(VersaoLeiauteSped versao)
        {
            return new ArquivoEFDFiscalV2(versao)
            {
                BlocoC = new BC
                {
                    RegC001 = new BC.RegistroC001
                    {
                        RegC100s = new List<BC.RegistroC100>
                        {
                            new BC.RegistroC100
                            {
                                RegC195s = new List<BC.RegistroC195>
                                {
                                    new BC.RegistroC195
                                    {
                                        CodObs = "000001",
                                        RegC197s = new List<BC.RegistroC197> { (BC.RegistroC197)Criar("C197") }
                                    }
                                }
                            }
                        }
                    }
                },
                BlocoE = new BE
                {
                    RegE001 = new BE.RegistroE001
                    {
                        RegE100s = new List<BE.RegistroE100>
                        {
                            new BE.RegistroE100
                            {
                                RegE110 = new BE.RegistroE110
                                {
                                    RegE111s = new List<BE.RegistroE111> { (BE.RegistroE111)Criar("E111") }
                                }
                            }
                        }
                    }
                }
            };
        }

        // Escritor antigo, na sobrecarga que recebe a versão e pula o campo que ainda não existe nela.
        [Theory]
        [MemberData(nameof(RegistrosComCampoNovo))]
        public void EscreverCamposComVersao_SoTrazOCampoNovoNo021(string registro, int camposAte020)
        {
            var linha020 = EscreverCamposSped.EscreverCampos(Criar(registro), VersaoLeiauteSped.V20, Dezembro2026, true);
            var linha021 = EscreverCamposSped.EscreverCampos(Criar(registro), VersaoLeiauteSped.V21, Janeiro2027, true);

            Assert.Equal(camposAte020, Campos(linha020).Length);
            Assert.Equal(camposAte020 + 1, Campos(linha021).Length);
            Assert.Equal(registro == "C180" ? CodigoProdutoDoTeste : "0", Campos(linha021).Last());
        }

        [Fact]
        public void Ler_Arquivo020_1921ContinuaComQuatroCampos()
        {
            var sped = new ArquivoEFDFiscal();

            sped.Ler(LinhasComSubApuracao("020", "|1921|COD123|Descrição Complementar do Ajuste|100,00|"));

            var registro = sped.Bloco1.Reg1001.Reg1900s[0].Reg1910s[0].Reg1920.Reg1921s[0];
            Assert.Equal("COD123", registro.CodAjApur);
            Assert.Equal(100m, registro.VlAjApur);
            Assert.Null(registro.IndBeneficio);
        }

        [Fact]
        public void Ler_Arquivo021_1921TrazOIndicador()
        {
            var sped = new ArquivoEFDFiscal();

            sped.Ler(LinhasComSubApuracao("021", "|1921|COD123|Descrição Complementar do Ajuste|100,00|2|"));

            var registro = sped.Bloco1.Reg1001.Reg1900s[0].Reg1910s[0].Reg1920.Reg1921s[0];
            Assert.Equal("COD123", registro.CodAjApur);
            Assert.Equal(100m, registro.VlAjApur);
            Assert.Equal(2, registro.IndBeneficio);
        }

        private static string[] LinhasComSubApuracao(string codigoVersao, string linha1921)
        {
            return new[]
            {
                "|0000|" + codigoVersao + "|0|01012027|31012027|EMPRESA YYY|77777777000191||GO|3106200|5204508|||A|1|",
                "|1001|0|1|",
                "|1900|1|Descrição Complementar|",
                "|1910|01012027|31012027|",
                "|1920|1000,00|500,00|1500,00|300,00|2000,00|1000,00|500,00|500,00|200,00|3000,00|500,00|50,00|",
                linha1921
            };
        }
    }
}

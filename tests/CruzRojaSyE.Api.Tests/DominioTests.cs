using CruzRojaSyE.Domain;

namespace CruzRojaSyE.Api.Tests;

public class DominioTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 17);

    [Theory]
    [InlineData(-1, EstadoStock.Caducado)]
    [InlineData(0, EstadoStock.ProximoCaducar)]   // caduca hoy: aún se puede usar, pero avisa
    [InlineData(30, EstadoStock.ProximoCaducar)]
    [InlineData(31, EstadoStock.Disponible)]
    public void Estado_del_stock_depende_de_la_caducidad(int diasHastaCaducar, EstadoStock esperado)
    {
        var item = new ItemStock { FechaCaducidad = Hoy.AddDays(diasHastaCaducar), Cantidad = 1 };
        Assert.Equal(esperado, item.EstadoEn(Hoy, diasAvisoCaducidad: 30));
    }

    [Fact]
    public void Sin_caducidad_esta_disponible_y_retirado_manda_sobre_todo()
    {
        Assert.Equal(EstadoStock.Disponible, new ItemStock().EstadoEn(Hoy, 30));
        Assert.Equal(EstadoStock.Retirado,
            new ItemStock { Retirado = true, FechaCaducidad = Hoy.AddDays(-10) }.EstadoEn(Hoy, 30));
    }

    [Fact]
    public void Edad_se_calcula_con_la_fecha_de_nacimiento_o_usa_la_estimada()
    {
        Assert.Equal(38, new PacienteAtencion { FechaNacimiento = new(1987, 12, 18) }.EdadEn(Hoy)); // cumple mañana
        Assert.Equal(40, new PacienteAtencion { FechaNacimiento = new(1986, 12, 17) }.EdadEn(Hoy));
        Assert.Equal(70, new PacienteAtencion { EdadEstimada = 70 }.EdadEn(Hoy));
    }

    [Theory]
    [InlineData(TipoProfesional.Medico, true)]
    [InlineData(TipoProfesional.Enfermero, true)]
    [InlineData(TipoProfesional.Farmaceutico, true)]
    [InlineData(TipoProfesional.Tes, false)]
    [InlineData(TipoProfesional.Voluntario, false)]
    public void Numero_de_colegiado_solo_obligatorio_para_titulados_sanitarios(TipoProfesional tipo, bool requiere) =>
        Assert.Equal(requiere, Usuario.RequiereColegiado(tipo));

    [Fact]
    public void Lectura_ambiental_fuera_de_rango()
    {
        var nevera = new Nevera { Nombre = "Nevera", TemperaturaMin = 2, TemperaturaMax = 8 };
        Assert.False(nevera.LecturaFueraDeRango(5, 40));
        Assert.True(nevera.LecturaFueraDeRango(9.5m, 40));
        Assert.True(nevera.LecturaFueraDeRango(1, 40));
    }
}

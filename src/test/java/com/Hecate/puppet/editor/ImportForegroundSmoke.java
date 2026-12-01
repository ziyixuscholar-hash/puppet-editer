package com.Hecate.puppet.editor;

import com.jme3.system.AppSettings;
import java.awt.Component;
import java.awt.Container;
import java.awt.Window;
import java.io.File;
import java.lang.reflect.Field;
import java.util.concurrent.Callable;
import java.util.concurrent.FutureTask;
import java.util.concurrent.TimeUnit;
import javax.swing.JDialog;
import javax.swing.JFileChooser;
import javax.swing.SwingUtilities;

public class ImportForegroundSmoke {
    static Object field(Object object, String name) throws Exception {
        Field f = object.getClass().getDeclaredField(name);
        f.setAccessible(true);
        return f.get(object);
    }
    static <T> T swing(Callable<T> task) throws Exception {
        FutureTask<T> result = new FutureTask<>(task);
        SwingUtilities.invokeLater(result);
        return result.get(6, TimeUnit.SECONDS);
    }
    static JFileChooser chooser(Component root) {
        if (root instanceof JFileChooser c) return c;
        if (root instanceof Container p) for (Component child : p.getComponents()) {
            JFileChooser found = chooser(child);
            if (found != null) return found;
        }
        return null;
    }
    static void click(PuppetEditorApp app) throws Exception {
        app.enqueue(() -> {
            PuppetEditorUI ui = (PuppetEditorUI)field(app, "editorUI");
            ButtonColumnPanel panel = ui.getButtonColumnPanel();
            Button button = (Button)field(panel, "addPartButton");
            int x = (int)field(button, "x") + (int)field(button, "width") / 2;
            int y = (int)field(button, "y") + (int)field(button, "height") / 2;
            if (!panel.handleMouseClick(x,y)) throw new AssertionError("Import button missed");
            return true;
        }).get(20, TimeUnit.SECONDS);
    }
    static void choose(PuppetEditorApp app, File file) throws Exception {
        click(app);
        for (int attempt=0; attempt<80; attempt++) {
            boolean completed = swing(() -> {
                for (Window w : Window.getWindows()) {
                    if (!(w instanceof JDialog d) || !d.isShowing() || !d.getTitle().startsWith("导入 Blender")) continue;
                    if (!d.isAlwaysOnTop()) throw new AssertionError("Dialog can go under GLFW");
                    if (!d.isFocused()) return false;
                    JFileChooser c = chooser(d);
                    if (c == null) throw new AssertionError("File chooser missing");
                    if (file == null) c.cancelSelection();
                    else {
                        c.setSelectedFile(file);
                        c.approveSelection();
                    }
                    return true;
                }
                return false;
            });
            if (completed) {
                for (int check=0; check<40; check++) {
                    boolean disposed = swing(() -> {
                        for (Window w : Window.getWindows()) if (w.isDisplayable() && w.isAlwaysOnTop()) return false;
                        return true;
                    });
                    if (disposed) return;
                    Thread.sleep(50);
                }
                throw new AssertionError("Topmost window left open");
            }
            Thread.sleep(100);
        }
        throw new AssertionError("Import dialog did not gain keyboard focus");
    }
    public static void main(String[] args) {
        int status=1;
        try {
            PuppetEditorApp app = PuppetEditorApp.createPixelEditor();
            AppSettings settings = new AppSettings(true);
            settings.setTitle("Puppet import foreground check");
            settings.setResolution(1280,800);
            settings.setAudioRenderer(null);
            app.setSettings(settings);
            app.start();
            choose(app, null);
            choose(app, new File(args[0]).getAbsoluteFile());
            boolean imported = app.enqueue(() -> ((EditorPuppetTestScene)field(app,"puppetTestScene")).getTestSkeleton().findBone("Cube") != null).get(10,TimeUnit.SECONDS);
            if (!imported) throw new AssertionError("Cube missing");
            app.stop(true);
            System.out.println("PASS: import button, topmost and focused twice, cancel, GLB import and topmost owner disposal.");
            status=0;
        } catch (Throwable t) { t.printStackTrace(); }
        System.exit(status);
    }
}

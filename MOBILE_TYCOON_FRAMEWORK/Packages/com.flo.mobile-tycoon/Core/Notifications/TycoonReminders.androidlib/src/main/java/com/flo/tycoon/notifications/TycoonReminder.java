package com.flo.tycoon.notifications;

import android.Manifest;
import android.app.Activity;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.os.Build;

import org.json.JSONException;
import org.json.JSONObject;

import java.util.Collections;
import java.util.HashSet;
import java.util.Set;
import java.util.TimeZone;
import java.util.UUID;

public final class TycoonReminder {
    private static final String CHANNEL = "tycoon_reminders";
    private static final String STORE = "tycoon_reminders";
    private static final String PENDING = "pending";
    private static final String POSTED = "posted";
    private static final String OPEN_TOKEN = "com.flo.tycoon.notifications.OPEN_TOKEN";
    private static final String LAUNCH_ACTION = "com.flo.tycoon.notifications.OPEN";
    private static final int REMINDER_ID = 1830;

    private TycoonReminder() { }

    public static boolean requiresPermission(Context context) {
        return Build.VERSION.SDK_INT >= 33
                && context.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)
                != PackageManager.PERMISSION_GRANTED;
    }

    public static boolean isEnabled(Context context) {
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        if (!store(context).getBoolean("enabled", false) || requiresPermission(context)) return false;
        if (Build.VERSION.SDK_INT >= 24 && !manager.areNotificationsEnabled()) return false;
        if (Build.VERSION.SDK_INT >= 26) {
            NotificationChannel channel = manager.getNotificationChannel(CHANNEL);
            return channel == null || channel.getImportance() != NotificationManager.IMPORTANCE_NONE;
        }
        return true;
    }

    public static synchronized void setEnabled(Context context, boolean enabled) {
        store(context).edit().putBoolean("enabled", enabled).apply();
        if (enabled) {
            createChannel(context.getSystemService(NotificationManager.class));
        } else {
            cancel(context);
            clearPosted(store(context));
        }
    }

    public static synchronized void schedule(Context context, String profile, String destination,
                                             String title, String body, long due) {
        cancelPending(context);
        if (!isEnabled(context) || !ReminderPolicy.hasDestination(profile, destination)
                || title == null || title.isEmpty() || body == null
                || due <= System.currentTimeMillis()) return;

        String token = UUID.randomUUID().toString();
        Intent reminder = alarmIntent(context)
                .putExtra(PENDING, token)
                .putExtra("profile", profile)
                .putExtra("destination", destination)
                .putExtra("title", title)
                .putExtra("body", body)
                .putExtra("due", due)
                .putExtra("zone", TimeZone.getDefault().getID());
        if (!store(context).edit().putString(PENDING, token).commit()) return;

        PendingIntent alarm = PendingIntent.getBroadcast(context, REMINDER_ID, reminder,
                PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_CANCEL_CURRENT | PendingIntent.FLAG_ONE_SHOT);
        context.getSystemService(AlarmManager.class).setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, due, alarm);
    }

    public static synchronized void cancel(Context context) {
        cancelPending(context);
        context.getSystemService(NotificationManager.class).cancel(REMINDER_ID);
    }

    static synchronized void deliver(Context context, Intent reminder) {
        SharedPreferences store = store(context);
        String token = reminder.getStringExtra(PENDING);
        if (!ReminderPolicy.matchesToken(token, store.getString(PENDING, null))) return;
        store.edit().remove(PENDING).apply();

        long now = System.currentTimeMillis();
        long due = reminder.getLongExtra("due", 0);
        TimeZone zone = TimeZone.getDefault();
        long remaining = ReminderPolicy.remainingDelivery(now, due, reminder.getStringExtra("zone"), zone,
                isEnabled(context));
        if (remaining == 0) return;

        String profile = reminder.getStringExtra("profile");
        String destination = reminder.getStringExtra("destination");
        String dayKey = ReminderPolicy.dayKey(now, zone);
        Set<String> shown = new HashSet<>(store.getStringSet(dayKey, Collections.emptySet()));
        if (!ReminderPolicy.recordDelivery(shown, profile, destination)) return;

        Intent launch = context.getPackageManager().getLaunchIntentForPackage(context.getPackageName());
        if (launch == null) return;
        launch.setAction(LAUNCH_ACTION).putExtra(OPEN_TOKEN, token)
                .addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP | Intent.FLAG_ACTIVITY_SINGLE_TOP);
        PendingIntent open = PendingIntent.getActivity(context, REMINDER_ID, launch,
                PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_CANCEL_CURRENT | PendingIntent.FLAG_ONE_SHOT);
        NotificationManager manager = context.getSystemService(NotificationManager.class);
        createChannel(manager);
        Notification.Builder builder;
        if (Build.VERSION.SDK_INT >= 26) {
            builder = new Notification.Builder(context, CHANNEL).setTimeoutAfter(remaining);
        } else {
            builder = new Notification.Builder(context).setPriority(Notification.PRIORITY_LOW);
        }
        Notification notification = builder.setSmallIcon(R.drawable.tycoon_reminder)
                .setContentTitle(reminder.getStringExtra("title"))
                .setContentText(reminder.getStringExtra("body"))
                .setContentIntent(open)
                .setAutoCancel(true)
                .build();

        // Persist the quota and route before posting so a cold tap can restore them.
        if (!store.edit().putStringSet(dayKey, shown)
                .putString(POSTED, token)
                .putString("profile", profile)
                .putString("destination", destination)
                .putLong("expires", ReminderPolicy.expiresAt(due))
                .commit()) return;
        manager.notify(REMINDER_ID, notification);
    }

    public static synchronized String takeRoute(Activity activity) {
        Intent launch = activity.getIntent();
        if (launch == null || !LAUNCH_ACTION.equals(launch.getAction())) return null;
        String token = launch.getStringExtra(OPEN_TOKEN);
        launch.removeExtra(OPEN_TOKEN);
        SharedPreferences store = store(activity);
        if (!ReminderPolicy.matchesToken(token, store.getString(POSTED, null))) return null;

        String profile = store.getString("profile", null);
        String destination = store.getString("destination", null);
        long expires = store.getLong("expires", 0);
        if (!clearPosted(store) || !ReminderPolicy.canOpen(System.currentTimeMillis(), expires,
                profile, destination, isEnabled(activity))) return null;
        try {
            return new JSONObject().put("profile", profile).put("destination", destination).toString();
        } catch (JSONException exception) {
            return null;
        }
    }

    private static void createChannel(NotificationManager manager) {
        if (Build.VERSION.SDK_INT < 26) return;
        NotificationChannel channel = new NotificationChannel(CHANNEL, "Rappels du parc",
                NotificationManager.IMPORTANCE_LOW);
        channel.setSound(null, null);
        channel.enableVibration(false);
        manager.createNotificationChannel(channel);
    }

    private static void cancelPending(Context context) {
        store(context).edit().remove(PENDING).apply();
        PendingIntent pending = PendingIntent.getBroadcast(context, REMINDER_ID, alarmIntent(context),
                PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_NO_CREATE | PendingIntent.FLAG_ONE_SHOT);
        if (pending == null) return;
        context.getSystemService(AlarmManager.class).cancel(pending);
        pending.cancel();
    }

    private static Intent alarmIntent(Context context) {
        return new Intent(context, ReminderReceiver.class);
    }

    private static SharedPreferences store(Context context) {
        return context.getSharedPreferences(STORE, Context.MODE_PRIVATE);
    }

    private static boolean clearPosted(SharedPreferences store) {
        return store.edit().remove(POSTED).remove("profile").remove("destination").remove("expires").commit();
    }
}
